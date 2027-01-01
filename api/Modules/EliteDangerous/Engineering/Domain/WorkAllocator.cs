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

// Partage le stock et ce que rapportent les échanges entre les travaux : tout ce qui est annoncé prêt l'est en même temps.
public sealed class WorkAllocator
{
    private readonly TradePlan _plan;
    private readonly Dictionary<string, int> _left;

    // Part du stock restant qui vient d'un échange, servie après ce que le commandant a déjà.
    private readonly Dictionary<string, int> _traded;

    public WorkAllocator(IReadOnlyDictionary<string, int> stock, TradePlan plan)
    {
        _plan = plan;
        _traded = plan.Trades.GroupBy(trade => trade.Receive.Symbol).ToDictionary(group => group.Key, group => group.Sum(trade => trade.Receive.Count));
        _left = stock.ToDictionary();
        foreach (var (symbol, count) in _traded)
        {
            _left[symbol] = _left.GetValueOrDefault(symbol) + count;
        }
    }

    public Dictionary<Work, Readiness> Allocate(IReadOnlyList<Work> works)
    {
        // Dans chaque projet, les modules qui montent un ingénieur d'abord.
        var raisers = works.Select(work => work.AfterLineId).OfType<long>().ToHashSet();
        var ordered = works
            .OrderBy(work => work.Project)
            .ThenByDescending(work => work.LineId is { } id && raisers.Contains(id))
            .ToList();
        var results = new Dictionary<Work, Readiness>();

        foreach (var work in ordered.Where(_plan.Ready.Contains))
        {
            if (Take([.. work.Steps.SelectMany(step => step.Needs)]) is { } traded)
            {
                results[work] = new Readiness(ReadinessStatus.Ready, traded, null, work.AfterLineId, []);
            }
        }
        var unfinished = ordered.Where(work => !results.ContainsKey(work)).ToList();
        var started = unfinished.Where(work => work.Open && !Waits(work, results)).ToDictionary(work => work, StartPartly);
        ShareTheRest(unfinished, started, results);
        return results;
    }

    private static bool Waits(Work work, Dictionary<Work, Readiness> results) =>
        work.AfterLineId is { } after && !results.Any(result => result.Key.LineId == after && result.Value.Status == ReadinessStatus.Ready);

    // Premiers grades faisables avec ce que les modules finis ont laissé.
    private Start StartPartly(Work work)
    {
        var done = 0;
        var needsTrades = false;
        while (done < work.Steps.Count && Take(work.Steps[done].Needs) is { } traded)
        {
            needsTrades |= traded;
            done++;
        }
        return new Start(done, needsTrades);
    }

    // Le reste du stock, puis ce qui manque à chacun.
    private void ShareTheRest(List<Work> works, Dictionary<Work, Start> started, Dictionary<Work, Readiness> results)
    {
        foreach (var work in works)
        {
            var start = started.GetValueOrDefault(work) ?? new Start(0, false);
            var missing = new List<MissingMaterial>();
            foreach (var need in Total(work.Steps.Skip(start.Steps).SelectMany(step => step.Needs)))
            {
                var taken = Math.Min(need.Count, _left.GetValueOrDefault(need.Symbol));
                Draw(need.Symbol, taken);
                if (taken < need.Count)
                {
                    missing.Add(new MissingMaterial(need.Symbol, need.Name, need.NameFr, need.Count - taken));
                }
            }
            var status = !work.Open ? ReadinessStatus.Locked
                : Waits(work, results) ? ReadinessStatus.AfterLine
                : missing.Count == 0 ? ReadinessStatus.Ready
                : ReadinessStatus.Lacking;
            var reachable = status == ReadinessStatus.Ready ? null : work.Steps.Take(start.Steps).LastOrDefault()?.Grade;
            results[work] = new Readiness(status, start.NeedsTrades, reachable, work.AfterLineId, missing);
        }
    }

    // Tout ou rien : vrai si une part vient d'un échange, null si le stock ne suffit pas et que rien n'a été pris.
    private bool? Take(List<BlueprintIngredient> needs)
    {
        var total = Total(needs);
        if (total.Any(need => need.Count > _left.GetValueOrDefault(need.Symbol)))
        {
            return null;
        }
        var traded = false;
        foreach (var need in total)
        {
            traded |= Draw(need.Symbol, need.Count);
        }
        return traded;
    }

    // Vrai si une part vient d'un échange.
    private bool Draw(string symbol, int count)
    {
        var left = _left.GetValueOrDefault(symbol) - count;
        _left[symbol] = left;
        if (left >= _traded.GetValueOrDefault(symbol))
        {
            return false;
        }
        _traded[symbol] = left;
        return true;
    }

    private static List<BlueprintIngredient> Total(IEnumerable<BlueprintIngredient> needs) =>
        [.. needs.GroupBy(need => need.Symbol).Select(group => group.First() with { Count = group.Sum(need => need.Count) })];

    private sealed record Start(int Steps, bool NeedsTrades);
}
