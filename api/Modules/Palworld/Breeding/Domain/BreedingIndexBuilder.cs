namespace Tools.Api.Modules.Palworld.Breeding.Domain;

// Toutes les paires (parentA, parentB) -> enfant du catalogue : ~48 000 paires non ordonnées pour
// 309 espèces. Jamais persisté ni mis en cache : le calcul complet prend moins d'une seconde, un
// cache ajouterait un état à invalider après chaque synchronisation pour rien.
public static class BreedingIndexBuilder
{
    public static List<BreedingPairResult> BuildAll(
        IReadOnlyList<BreedingPal> allPals,
        IReadOnlyList<BreedingExceptionEntry> exceptions)
    {
        var results = new List<BreedingPairResult>();
        var exceptionCoveredPairs = new HashSet<(long Lo, long Hi)>();
        var specialChildren = exceptions.Select(e => e.ChildPalId).ToHashSet();
        var formulaCandidates = BuildFormulaCandidates(allPals, specialChildren);

        foreach (var e in exceptions)
        {
            results.Add(new BreedingPairResult(
                e.ParentAPalId, e.ParentAGender, e.ParentBPalId, e.ParentBGender,
                BreedingRule.Exception, e.ChildPalId, null));
            exceptionCoveredPairs.Add(PairKey(e.ParentAPalId, e.ParentBPalId));
        }

        for (var i = 0; i < allPals.Count; i++)
        {
            var a = allPals[i];
            if (a.CombiRank is not { } rankA) continue;

            for (var j = i; j < allPals.Count; j++)
            {
                var b = allPals[j];
                if (b.CombiRank is not { } rankB) continue;
                if (exceptionCoveredPairs.Contains(PairKey(a.Id, b.Id))) continue;

                var targetRank = BreedingEngine.FloorDiv(rankA + rankB + 1, 2);
                var child = FindFormulaChild(targetRank, formulaCandidates);
                results.Add(new BreedingPairResult(
                    a.Id, null, b.Id, null, BreedingRule.Formula, child.Id,
                    new FormulaDetails(rankA, rankB, targetRank, Math.Abs(child.CombiRank!.Value - targetRank))));
            }
        }

        return results;
    }

    private static (long Lo, long Hi) PairKey(long a, long b) => a <= b ? (a, b) : (b, a);

    // Une seule espèce par rang : celle de plus haute priorité, la première rencontrée à égalité.
    private static List<BreedingPal> BuildFormulaCandidates(IReadOnlyList<BreedingPal> allPals, HashSet<long> specialChildren)
    {
        var bestByRank = new Dictionary<int, BreedingPal>();
        foreach (var pal in allPals)
        {
            if (pal.IgnoreCombi || pal.CombiRank is not { } rank || pal.CombiDuplicatePriority is null
                || specialChildren.Contains(pal.Id)) continue;

            if (!bestByRank.TryGetValue(rank, out var current)
                || pal.CombiDuplicatePriority > current.CombiDuplicatePriority)
            {
                bestByRank[rank] = pal;
            }
        }

        return bestByRank.Values.OrderBy(pal => pal.CombiRank).ToList();
    }

    private static BreedingPal FindFormulaChild(int targetRank, List<BreedingPal> candidates)
    {
        var low = 0;
        var high = candidates.Count - 1;
        while (low <= high)
        {
            var mid = (int)((uint)(low + high) >> 1);
            var rank = candidates[mid].CombiRank!.Value;
            if (rank == targetRank) return candidates[mid];
            if (rank < targetRank) low = mid + 1;
            else high = mid - 1;
        }

        var lower = high >= 0 ? candidates[high] : null;
        var upper = low < candidates.Count ? candidates[low] : null;
        if (lower is null) return upper!;
        if (upper is null) return lower;

        var lowerDistance = Math.Abs(lower.CombiRank!.Value - targetRank);
        var upperDistance = Math.Abs(upper.CombiRank!.Value - targetRank);
        if (upperDistance < lowerDistance) return upper;
        if (lowerDistance < upperDistance) return lower;
        return lower.CombiDuplicatePriority > upper.CombiDuplicatePriority ? lower : upper;
    }
}
