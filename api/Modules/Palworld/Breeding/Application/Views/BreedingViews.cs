using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Views;

public sealed record BreedingSpeciesRefView(long Id, string Tribe, string Name, int? CombiRank)
{
    public static BreedingSpeciesRefView? From(BreedingPal? pal) =>
        pal is null ? null : new BreedingSpeciesRefView(pal.Id, pal.Tribe, pal.Name, pal.CombiRank);
}

public sealed record BreedingFormulaDetailsView(int ParentARank, int ParentBRank, int TargetRank, int Distance)
{
    public static BreedingFormulaDetailsView? From(FormulaDetails? details) =>
        details is null
            ? null
            : new BreedingFormulaDetailsView(details.ParentARank, details.ParentBRank, details.TargetRank, details.Distance);
}

public sealed record BreedingExceptionDetailsView(string? ParentAGender, string? ParentBGender);

// `formula` est renseigné pour la formule, `exception` pour une combinaison fixe : jamais les deux.
public sealed record BreedingResultView(
    BreedingSpeciesRefView? ParentA,
    BreedingSpeciesRefView? ParentB,
    BreedingSpeciesRefView? Child,
    string Rule,
    BreedingFormulaDetailsView? Formula,
    BreedingExceptionDetailsView? Exception)
{
    public static BreedingResultView From(
        BreedingPal parentA, BreedingPal parentB, BreedingPal? child, BreedingComputation computation)
    {
        var isException = computation.Rule == BreedingRule.Exception;
        return new BreedingResultView(
            BreedingSpeciesRefView.From(parentA),
            BreedingSpeciesRefView.From(parentB),
            BreedingSpeciesRefView.From(child),
            BreedingRuleCodes.ToCode(computation.Rule),
            isException ? null : BreedingFormulaDetailsView.From(computation.FormulaDetails),
            isException
                ? new BreedingExceptionDetailsView(
                    GenderCodes.ToCode(computation.ExceptionParentAGender),
                    GenderCodes.ToCode(computation.ExceptionParentBGender))
                : null);
    }
}

public sealed record BreedingCombinationView(
    BreedingSpeciesRefView? ParentA,
    BreedingSpeciesRefView? ParentB,
    string? ParentAGender,
    string? ParentBGender,
    string Rule,
    BreedingFormulaDetailsView? Formula,
    BreedingSpeciesRefView? Child)
{
    public static BreedingCombinationView From(
        BreedingPal? parentA, BreedingPal? parentB, BreedingPal? child, BreedingPairResult pair) =>
        new(
            BreedingSpeciesRefView.From(parentA),
            BreedingSpeciesRefView.From(parentB),
            GenderCodes.ToCode(pair.ParentAGender),
            GenderCodes.ToCode(pair.ParentBGender),
            BreedingRuleCodes.ToCode(pair.Rule),
            BreedingFormulaDetailsView.From(pair.FormulaDetails),
            BreedingSpeciesRefView.From(child));
}

public sealed record BreedingRuleView(
    long ParentAPalId,
    string? ParentAGender,
    long ParentBPalId,
    string? ParentBGender,
    long ChildPalId);
