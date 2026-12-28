using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Où aller pour faire la wishlist : visites possibles dans l'ordre de passage, puis déblocages, prérequis d'abord.
public sealed record EngineerPlan(string CommanderFid, List<EngineerVisit> Visits, List<EngineerUnlock> Unlocks, List<EngineerCard> Engineers)
{
    public static EngineerPlan Of(
        CommanderState state, ShoppingList shopping, IReadOnlyList<Engineer> engineers, GalacticPosition from)
    {
        var stock = state.Stock();
        var standings = (state.Engineers?.Engineers ?? []).ToLookup(standing => standing.Name);
        var cards = engineers
            .Select(engineer => EngineerCard.Of(engineer, engineer.ReferrersAmong(engineers), standings[engineer.Name].FirstOrDefault(), stock, from))
            .ToDictionary(card => card.Name);

        var jobs = shopping.Lines.Select(line => new Job(line.LineId, null, line.Engineers, line.Needs))
            .Concat(shopping.Crafts.Select(craft => new Job(null, craft, craft.Engineers, craft.Needs)))
            .Select(job => job with { Engineers = [.. job.Engineers.Where(engineer => cards.ContainsKey(engineer.Name))] })
            .Where(job => job.Engineers.Count > 0)
            .ToList();
        var open = jobs.Where(job => job.Engineers.Any(engineer => engineer.Progress == EngineerProgress.Unlocked)).ToList();

        return new EngineerPlan(state.CommanderFid,
            ToVisits(open, engineers.ToDictionary(engineer => engineer.Name), stock, from),
            ToUnlocks([.. jobs.Except(open)], cards),
            [.. cards.Values.OrderBy(card => card.Name, StringComparer.Ordinal)]);
    }

    // Arrêts dans l'ordre de passage : de proche en proche depuis la position de départ.
    private static List<EngineerVisit> ToVisits(
        List<Job> jobs, Dictionary<string, Engineer> engineers, Dictionary<string, int> stock, GalacticPosition from)
    {
        var stops = ChooseStops(jobs, engineers, from);
        var left = new Dictionary<string, int>(stock);
        var visits = new List<EngineerVisit>();
        var position = from;
        while (stops.Count > 0)
        {
            var next = stops.MinBy(stop => position.DistanceTo(stop.Engineer.Position));
            stops.Remove(next);
            visits.Add(new EngineerVisit(next.Engineer.Name, position.DistanceTo(next.Engineer.Position),
                [.. next.Jobs.Where(job => job.LineId is not null).Select(job => job.LineId!.Value)],
                [.. next.Jobs.Where(job => job.Craft is not null).Select(job => job.Craft!)],
                Spend(next.Jobs.SelectMany(job => job.Needs), left)));
            position = next.Engineer.Position;
        }
        return visits;
    }

    // Le moins d'arrêts possible : à chaque tour, l'ingénieur qui sert le plus de lignes restantes.
    private static List<(Engineer Engineer, List<Job> Jobs)> ChooseStops(
        List<Job> jobs, Dictionary<string, Engineer> engineers, GalacticPosition from)
    {
        var stops = new List<(Engineer Engineer, List<Job> Jobs)>();
        var remaining = jobs.ToList();
        while (remaining.Count > 0)
        {
            var best = remaining
                .SelectMany(job => job.Usable().Select(name => (Name: name, Job: job)))
                .GroupBy(choice => choice.Name, choice => choice.Job)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => from.DistanceTo(engineers[group.Key].Position))
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .First();
            stops.Add((engineers[best.Key], [.. best]));
            remaining = [.. remaining.Except(best)];
        }
        return stops;
    }

    // Retire du stock ce qu'une visite consomme ; rend le nombre d'unités qui manquent.
    private static int Spend(IEnumerable<StockLine> needs, Dictionary<string, int> stock)
    {
        var missing = 0;
        foreach (var need in needs)
        {
            var owned = stock.GetValueOrDefault(need.Symbol);
            missing += Math.Max(0, need.Count - owned);
            stock[need.Symbol] = Math.Max(0, owned - need.Count);
        }
        return missing;
    }

    // Pour chaque ligne bloquée, l'ingénieur le plus proche d'être débloqué, précédé de ceux qui le font connaître.
    private static List<EngineerUnlock> ToUnlocks(List<Job> jobs, Dictionary<string, EngineerCard> cards)
    {
        var chosen = jobs
            .Select(job => (Job: job, Path: job.Engineers
                .Select(engineer => PathTo(engineer.Name, cards, []))
                .OrderBy(path => path.Sum(name => cards[name].StepsLeft))
                .ThenBy(path => cards[path[^1]].Distance)
                .First()))
            .OrderBy(choice => choice.Path.Sum(name => cards[name].StepsLeft))
            .ThenBy(choice => cards[choice.Path[^1]].Distance)
            .ToList();
        return
        [
            .. chosen.SelectMany(choice => choice.Path).Distinct().Select(name =>
            {
                var served = chosen.Where(choice => choice.Path[^1] == name).Select(choice => choice.Job).ToList();
                return new EngineerUnlock(name,
                    [.. served.Where(job => job.LineId is not null).Select(job => job.LineId!.Value)],
                    [.. served.Where(job => job.Craft is not null).Select(job => job.Craft!)]);
            })
        ];
    }

    private static List<string> PathTo(string name, Dictionary<string, EngineerCard> cards, HashSet<string> seen)
    {
        var card = cards[name];
        if (!seen.Add(name))
        {
            return [];
        }
        var before = card.Step == EngineerStep.Discover
            ? card.Referrers.Where(referrer => !cards[referrer].Refers).SelectMany(referrer => PathTo(referrer, cards, seen))
            : [];
        return [.. before, name];
    }

    // Ligne de wishlist ou recette à pied à faire chez un ingénieur.
    private sealed record Job(long? LineId, ShoppingCraft? Craft, List<LineEngineer> Engineers, List<StockLine> Needs)
    {
        // Ceux qui ont déjà le rang voulu ; à défaut, les débloqués au rang le plus haut.
        public IEnumerable<string> Usable()
        {
            var ready = Engineers.Where(engineer => engineer.Ready).ToList();
            var unlocked = Engineers.Where(engineer => engineer.Progress == EngineerProgress.Unlocked).ToList();
            return (ready.Count > 0 ? ready : unlocked.Where(engineer => engineer.Rank == unlocked.Max(other => other.Rank)))
                .Select(engineer => engineer.Name);
        }
    }
}

// Distance : depuis l'arrêt précédent, en années-lumière. Missing : unités absentes du stock, une fois servis les arrêts précédents.
public sealed record EngineerVisit(string Engineer, double Distance, List<long> LineIds, List<ShoppingCraft> Crafts, int Missing);

// LineIds et Crafts : ce que ce déblocage ouvre ; vides pour un simple prérequis.
public sealed record EngineerUnlock(string Engineer, List<long> LineIds, List<ShoppingCraft> Crafts);

public sealed record UnlockItem(string Symbol, string Name, string? NameFr, int Needed, int Owned);

// Prochaine étape avec un ingénieur : le découvrir, le rencontrer, le débloquer ; Done une fois débloqué.
public static class EngineerStep
{
    public const string Discover = "DISCOVER";
    public const string Meet = "MEET";
    public const string Unlock = "UNLOCK";
    public const string Done = "DONE";
    public const string Barred = "BARRED";
}

// Un ingénieur et où en est le commandant avec lui. Step : une valeur d'EngineerStep. Distance : depuis le commandant.
public sealed record EngineerCard(
    string Name, string? System, string? Base, bool PermitRequired, bool Odyssey, double Distance, string? Progress, int? Rank, string Step,
    List<string> Referrers, string? Meeting, string? Unlock, string? Reputation, List<UnlockItem> UnlockItems)
{
    private const int ReferralRank = 3;

    // Fait connaître les suivants : débloqué, et au rang 3 pour un ingénieur de vaisseau (ceux à pied n'ont pas de rang).
    public bool Refers => Progress == EngineerProgress.Unlocked && (Odyssey || Rank >= ReferralRank);

    // Étapes avant de s'en servir ; un ingénieur débloqué n'est dans un chemin que pour monter en rang.
    public int StepsLeft => Step switch { EngineerStep.Discover => 3, EngineerStep.Meet => 2, EngineerStep.Barred => 4, _ => 1 };

    public static EngineerCard Of(
        Engineer engineer, List<string> referrers, EngineerStanding? standing, Dictionary<string, int> stock, GalacticPosition from) =>
        new(engineer.Name, engineer.System, engineer.Base, engineer.PermitRequired, engineer.Odyssey, from.DistanceTo(engineer.Position),
            standing?.Progress, standing?.Rank, StepOf(standing?.Progress, referrers), referrers, engineer.Meeting, engineer.Unlock,
            engineer.Reputation,
            [.. engineer.UnlockItems.Select(item => new UnlockItem(item.Symbol, item.Name, item.NameFr, item.Count, stock.GetValueOrDefault(item.Symbol)))]);

    private static string StepOf(string? progress, List<string> referrers) => progress switch
    {
        EngineerProgress.Unlocked => EngineerStep.Done,
        EngineerProgress.Invited or EngineerProgress.Acquainted => EngineerStep.Unlock,
        EngineerProgress.Barred => EngineerStep.Barred,
        null when referrers.Count > 0 => EngineerStep.Discover,
        _ => EngineerStep.Meet
    };
}
