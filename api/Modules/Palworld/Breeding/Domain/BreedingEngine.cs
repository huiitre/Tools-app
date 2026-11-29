namespace Tools.Api.Modules.Palworld.Breeding.Domain;

// Enfant d'un couple : les combinaisons fixes d'abord, la formule du jeu ensuite.
//
// Formule : rang cible = floor((rangA + rangB + 1) / 2), puis l'espèce éligible de rang le plus
// proche ; à distance égale, la priorité de reproduction la plus élevée l'emporte. Ne sont pas
// éligibles les espèces `ignoreCombi`, celles sans rang, et tous les enfants de combinaisons fixes.
public static class BreedingEngine
{
    public static BreedingComputation Compute(
        BreedingPal parentA,
        Gender? genderA,
        BreedingPal parentB,
        Gender? genderB,
        IReadOnlyList<BreedingExceptionEntry> exceptions,
        IReadOnlyList<BreedingPal> allPals)
    {
        var exceptionMatch = MatchException(parentA.Id, genderA, parentB.Id, genderB, exceptions);
        if (exceptionMatch is not null)
        {
            return exceptionMatch;
        }

        var targetRank = FloorDiv(parentA.CombiRank!.Value + parentB.CombiRank!.Value + 1, 2);
        var specialChildren = exceptions.Select(e => e.ChildPalId).ToHashSet();
        BreedingPal? best = null;
        var bestDistance = int.MaxValue;

        foreach (var candidate in allPals)
        {
            if (!IsFormulaCandidate(candidate, specialChildren)) continue;

            var distance = Math.Abs(candidate.CombiRank!.Value - targetRank);
            if (best is null
                || distance < bestDistance
                || (distance == bestDistance && candidate.CombiDuplicatePriority > best.CombiDuplicatePriority))
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        if (best is null)
        {
            throw new InvalidOperationException(
                $"Aucune espèce Palworld éligible à la formule de reproduction (rang cible {targetRank}).");
        }

        return BreedingComputation.Formula(
            best.Id,
            new FormulaDetails(parentA.CombiRank.Value, parentB.CombiRank.Value, targetRank, bestDistance));
    }

    // Division entière arrondie vers le bas, comme Math.floorDiv : `/` arrondit vers zéro.
    public static int FloorDiv(int dividend, int divisor)
    {
        var quotient = dividend / divisor;
        return dividend % divisor != 0 && (dividend < 0) != (divisor < 0) ? quotient - 1 : quotient;
    }

    private static bool IsFormulaCandidate(BreedingPal candidate, HashSet<long> specialChildren) =>
        !candidate.IgnoreCombi
        && candidate.CombiRank is not null
        && candidate.CombiDuplicatePriority is not null
        && !specialChildren.Contains(candidate.Id);

    // Une combinaison fixe stocke sa propre paire ordonnée, alors que A et B ne sont que des
    // étiquettes d'appel : les deux permutations sont testées, et le sexe de chaque étiquette suit
    // la permutation qui a correspondu.
    private static BreedingComputation? MatchException(
        long aId, Gender? genderA, long bId, Gender? genderB, IReadOnlyList<BreedingExceptionEntry> exceptions)
    {
        foreach (var e in exceptions)
        {
            if (MatchesSlot(e.ParentAPalId, e.ParentAGender, aId, genderA)
                && MatchesSlot(e.ParentBPalId, e.ParentBGender, bId, genderB))
            {
                return BreedingComputation.Exception(e.ChildPalId, e.ParentAGender, e.ParentBGender);
            }

            if (MatchesSlot(e.ParentAPalId, e.ParentAGender, bId, genderB)
                && MatchesSlot(e.ParentBPalId, e.ParentBGender, aId, genderA))
            {
                return BreedingComputation.Exception(e.ChildPalId, e.ParentBGender, e.ParentAGender);
            }
        }

        return null;
    }

    private static bool MatchesSlot(long exceptionPalId, Gender? exceptionGender, long inputPalId, Gender? inputGender) =>
        exceptionPalId == inputPalId && (exceptionGender is null || exceptionGender == inputGender);
}
