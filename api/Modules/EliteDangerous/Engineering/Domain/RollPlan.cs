using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Essais à prévoir par grade, selon le rang chez l'ingénieur. Règle et montée de rang relevées dans les journaux du jeu.
public static class RollPlan
{
    private const int FirstRank = 1;
    private const int TopRank = 5;
    private const int MostRolls = 5;

    // Un vaisseau ou projet après l'autre, dans l'ordre des lignes : chacune fait monter le rang pour les suivantes. Une ligne réglée à la main garde ses essais.
    public static Dictionary<long, PlannedRolls> Of(IEnumerable<WishlistLine> lines, BlueprintIndex blueprints, EngineerStandings? standings)
    {
        var ranks = (standings?.Engineers ?? [])
            .Where(standing => standing.Progress == EngineerProgress.Unlocked)
            .GroupBy(standing => standing.Name)
            .ToDictionary(group => group.Key, group => group.Max(standing => standing.Rank) ?? FirstRank);
        var raisedBy = new Dictionary<string, long>();
        var plan = new Dictionary<long, PlannedRolls>();

        foreach (var line in lines.GroupBy(line => (line.ShipId, line.BuildId)).SelectMany(project => project))
        {
            var wanted = Enumerable.Range(1, 5).Where(grade => line.Rolls[grade - 1] > 0).ToList();
            var top = blueprints.Find(line.Target, line.Blueprint, false)?.Grades.FirstOrDefault(entry => entry.Grade == wanted.LastOrDefault());
            var engineer = top?.EngineersWith(blueprints.Find(line.Target, line.Experimental, true))
                .OrderByDescending(name => ranks.GetValueOrDefault(name))
                .ThenBy(name => name, StringComparer.Ordinal)
                .FirstOrDefault();
            // Aucun ingénieur débloqué : il commencera au premier rang. Plan sans ingénieur connu : essais du rang le plus haut.
            var rank = engineer is null ? TopRank : ranks.GetValueOrDefault(engineer, FirstRank);
            List<int> needed = [.. Enumerable.Range(1, 5).Select(grade => wanted.Contains(grade) ? RollsFor(line, grade, rank) : 0)];
            long? after = engineer is not null && !line.ManualRolls && raisedBy.TryGetValue(engineer, out var raiser) ? raiser : null;
            plan[line.Id] = new PlannedRolls(line.ManualRolls ? line.Rolls : needed, after);

            var finished = wanted.All(grade => plan[line.Id].Rolls[grade - 1] >= needed[grade - 1]);
            if (engineer is not null && finished && rank < TopRank && wanted[^1] >= rank)
            {
                ranks[engineer] = Math.Min(TopRank, wanted[^1] + 1);
                raisedBy[engineer] = line.Id;
            }
        }
        return plan;
    }

    // Chaque vaisseau ou projet compté comme s'il était fait en premier.
    public static List<WishlistLine> ByProject(IEnumerable<WishlistLine> lines, BlueprintIndex blueprints, EngineerStandings? standings) =>
    [
        .. lines
            .GroupBy(line => (line.ShipId, line.BuildId))
            .SelectMany(project => WithRolls([.. project], Of(project, blueprints, standings)))
            .OrderBy(line => line.Id)
    ];

    private static IEnumerable<WishlistLine> WithRolls(List<WishlistLine> lines, Dictionary<long, PlannedRolls> plan) =>
        lines.Select(line => line with { Rolls = plan[line.Id].Rolls });

    // 5 essais au rang qui ouvre le grade, un de moins par rang au-dessus.
    private static int RollsFor(WishlistLine line, int grade, int rank)
    {
        var rolls = Math.Min(MostRolls, MostRolls - rank + grade);
        return rolls == 3 && IsHeavyDutyArmour(line) ? 4 : rolls;
    }

    // Le jeu y compte 33 % par essai au lieu d'un tiers : le 3e s'arrête à 99 %.
    private static bool IsHeavyDutyArmour(WishlistLine line) => line is { Target: "Armour", Blueprint: "Heavy Duty" };
}

// AfterLineId : ligne qui monte l'ingénieur au rang compté ici, null si le rang actuel suffit.
public sealed record PlannedRolls(List<int> Rolls, long? AfterLineId);
