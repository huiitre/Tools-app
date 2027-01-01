namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Où en est une amélioration ou une recette voulue avec le stock du commandant.
public static class ReadinessStatus
{
    public const string Ready = "READY";
    public const string Lacking = "LACKING";
    public const string AfterLine = "AFTER_LINE";
    public const string Locked = "LOCKED";
}

// NeedsTrades : ce qui est faisable passe d'abord par un courtier. ReachableGrade : grade faisable d'une ligne incomplète.
// AfterLineId : module qui doit monter l'ingénieur avant. Missing : ce qui manque encore une fois les échanges faits.
public sealed record Readiness(string Status, bool NeedsTrades, int? ReachableGrade, long? AfterLineId, List<MissingMaterial> Missing);

public sealed record MissingMaterial(string Symbol, string Name, string? NameFr, int Count);

// Étape d'un travail : un grade avec tous ses essais, ou l'expérimental (grade nul).
public sealed record WorkStep(int? Grade, List<BlueprintIngredient> Needs);

// Project : rang du vaisseau ou du projet, servis l'un après l'autre. Open : un ingénieur débloqué, ou aucun requis.
public sealed record Work(int Project, long? LineId, bool Open, long? AfterLineId, List<WorkStep> Steps);

// Partage le stock et les échanges entre les travaux : tout ce qui est annoncé prêt l'est en même temps.
public sealed class WorkAllocator(IReadOnlyDictionary<string, int> stock, MaterialTrader trader)
{
    private readonly Dictionary<string, int> _left = stock.ToDictionary();
    private readonly List<MaterialTrade> _trades = [];

    // Part du stock restant qui vient d'un échange, servie après ce que le commandant a déjà.
    private readonly Dictionary<string, int> _traded = [];

    // Échanges regroupés par paire, ceux qui finissent un module d'abord.
    public List<MaterialTrade> Trades =>
    [
        .. _trades
            .GroupBy(trade => (Give: trade.Give.Symbol, Receive: trade.Receive.Symbol))
            .Select(group => group.First() with
            {
                Give = group.First().Give with { Count = group.Sum(trade => trade.Give.Count) },
                Receive = group.First().Receive with { Count = group.Sum(trade => trade.Receive.Count) }
            })
    ];

    public Dictionary<Work, Readiness> Allocate(IReadOnlyList<Work> works)
    {
        // Dans chaque projet, les modules qui montent un ingénieur d'abord.
        var raisers = works.Select(work => work.AfterLineId).OfType<long>().ToHashSet();
        var ordered = works
            .OrderBy(work => work.Project)
            .ThenByDescending(work => work.LineId is { } id && raisers.Contains(id))
            .ToList();
        var results = new Dictionary<Work, Readiness>();

        // Une famille que les échanges couvrent en entier l'est d'un seul tenant : module par module, le surplus se dépense moins bien.
        Receive(trader.PlanCoveredFamilies(Lacking(Total(works.SelectMany(work => work.Steps).SelectMany(step => step.Needs)))));
        FinishWhole(ordered, results);
        var unfinished = ordered.Where(work => !results.ContainsKey(work)).ToList();
        var started = unfinished.Where(work => CanStart(work, results)).ToDictionary(work => work, StartPartly);
        ShareTheRest(unfinished, started, results);
        return results;
    }

    private void FinishWhole(List<Work> works, Dictionary<Work, Readiness> results)
    {
        foreach (var project in works.GroupBy(work => work.Project))
        {
            foreach (var lastResort in new[] { false, true })
            {
                foreach (var work in project.Where(work => !results.ContainsKey(work) && CanStart(work, results)))
                {
                    if (Take([.. work.Steps.SelectMany(step => step.Needs)], lastResort) is { } traded)
                    {
                        results[work] = new Readiness(ReadinessStatus.Ready, traded, null, work.AfterLineId, []);
                    }
                }
            }
        }
    }

    private static bool CanStart(Work work, Dictionary<Work, Readiness> results) => work.Open && !Waits(work, results);

    private static bool Waits(Work work, Dictionary<Work, Readiness> results) =>
        work.AfterLineId is { } after && !results.Any(result => result.Key.LineId == after && result.Value.Status == ReadinessStatus.Ready);

    // Premiers grades faisables avec ce que les modules finis ont laissé.
    private Start StartPartly(Work work)
    {
        var done = 0;
        var needsTrades = false;
        while (done < work.Steps.Count && Take(work.Steps[done].Needs, lastResort: false) is { } traded)
        {
            needsTrades |= traded;
            done++;
        }
        return new Start(done, needsTrades);
    }

    // Le reste du stock et des échanges, puis ce qui manque à chacun.
    private void ShareTheRest(List<Work> works, Dictionary<Work, Start> started, Dictionary<Work, Readiness> results)
    {
        var remaining = works.ToDictionary(work => work,
            work => Total(work.Steps.Skip(started.GetValueOrDefault(work)?.Steps ?? 0).SelectMany(step => step.Needs)));
        Receive(trader.Plan(Lacking(Total(remaining.Values.SelectMany(needs => needs)))));

        foreach (var work in works)
        {
            var start = started.GetValueOrDefault(work);
            var missing = new List<MissingMaterial>();
            foreach (var need in remaining[work])
            {
                var taken = Math.Min(need.Count, _left.GetValueOrDefault(need.Symbol));
                _left[need.Symbol] = _left.GetValueOrDefault(need.Symbol) - taken;
                if (taken < need.Count)
                {
                    missing.Add(new MissingMaterial(need.Symbol, need.Name, need.NameFr, need.Count - taken));
                }
            }
            var status = !work.Open ? ReadinessStatus.Locked
                : Waits(work, results) ? ReadinessStatus.AfterLine
                : missing.Count == 0 ? ReadinessStatus.Ready
                : ReadinessStatus.Lacking;
            results[work] = status == ReadinessStatus.Ready
                ? new Readiness(status, true, null, work.AfterLineId, [])
                : new Readiness(status, start?.NeedsTrades ?? false,
                    work.Steps.Take(start?.Steps ?? 0).LastOrDefault()?.Grade, work.AfterLineId, missing);
        }
    }

    // Tout ou rien : vrai si des échanges ont servi, null si c'est infaisable et que rien n'a été pris.
    private bool? Take(List<BlueprintIngredient> needs, bool lastResort)
    {
        var total = Total(needs);
        if (trader.TryPlan(Lacking(total), lastResort) is not { } trades)
        {
            return null;
        }
        Receive(trades);
        var traded = false;
        foreach (var need in total)
        {
            _left[need.Symbol] = _left.GetValueOrDefault(need.Symbol) - need.Count;
            if (_left[need.Symbol] < _traded.GetValueOrDefault(need.Symbol))
            {
                _traded[need.Symbol] = _left[need.Symbol];
                traded = true;
            }
        }
        return traded;
    }

    private void Receive(List<MaterialTrade> trades)
    {
        _trades.AddRange(trades);
        foreach (var trade in trades)
        {
            _left[trade.Receive.Symbol] = _left.GetValueOrDefault(trade.Receive.Symbol) + trade.Receive.Count;
            _traded[trade.Receive.Symbol] = _traded.GetValueOrDefault(trade.Receive.Symbol) + trade.Receive.Count;
        }
    }

    private Dictionary<string, int> Lacking(List<BlueprintIngredient> needs) => needs
        .Where(need => need.Count > _left.GetValueOrDefault(need.Symbol))
        .ToDictionary(need => need.Symbol, need => need.Count - _left.GetValueOrDefault(need.Symbol));

    private static List<BlueprintIngredient> Total(IEnumerable<BlueprintIngredient> needs) =>
        [.. needs.GroupBy(need => need.Symbol).Select(group => group.First() with { Count = group.Sum(need => need.Count) })];

    private sealed record Start(int Steps, bool NeedsTrades);
}
