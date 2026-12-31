using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Essais à prévoir par grade, selon le rang chez l'ingénieur. Règle et montée de rang relevées dans les journaux du jeu.
public static class RollPlan
{
    private const int FirstRank = 1;
    private const int TopRank = 5;
    private const int MostRolls = 5;

    // Lignes dans l'ordre où elles seront faites : chacune fait monter le rang pour les suivantes. Une ligne réglée à la main garde ses essais.
    public static Dictionary<long, List<int>> Of(IEnumerable<WishlistLine> lines, BlueprintIndex blueprints, EngineerStandings? standings)
    {
        var ranks = (standings?.Engineers ?? [])
            .Where(standing => standing.Progress == EngineerProgress.Unlocked)
            .GroupBy(standing => standing.Name)
            .ToDictionary(group => group.Key, group => group.Max(standing => standing.Rank) ?? FirstRank);
        var plan = new Dictionary<long, List<int>>();

        foreach (var line in lines)
        {
            var wanted = Enumerable.Range(1, 5).Where(grade => line.Rolls[grade - 1] > 0).ToList();
            var top = blueprints.Find(line.Target, line.Blueprint, false)?.Grades.FirstOrDefault(entry => entry.Grade == wanted.LastOrDefault());
            var engineer = top?.EngineersWith(blueprints.Find(line.Target, line.Experimental, true))
                .OrderByDescending(name => ranks.GetValueOrDefault(name))
                .ThenBy(name => name, StringComparer.Ordinal)
                .FirstOrDefault();
            // Aucun ingénieur débloqué : il commencera au premier rang. Plan sans ingénieur connu : essais du rang le plus haut.
            var rank = engineer is null ? TopRank : ranks.GetValueOrDefault(engineer, FirstRank);
            List<int> needed = [.. Enumerable.Range(1, 5).Select(grade => wanted.Contains(grade) ? RollsFor(grade, rank) : 0)];
            plan[line.Id] = line.ManualRolls ? line.Rolls : needed;

            var finished = wanted.All(grade => plan[line.Id][grade - 1] >= needed[grade - 1]);
            if (engineer is not null && finished && wanted[^1] >= rank)
            {
                ranks[engineer] = Math.Min(TopRank, wanted[^1] + 1);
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

    private static IEnumerable<WishlistLine> WithRolls(List<WishlistLine> lines, Dictionary<long, List<int>> plan) =>
        lines.Select(line => line with { Rolls = plan[line.Id] });

    // 5 essais au rang qui ouvre le grade, un de moins par rang au-dessus.
    private static int RollsFor(int grade, int rank) => Math.Min(MostRolls, MostRolls - rank + grade);
}
