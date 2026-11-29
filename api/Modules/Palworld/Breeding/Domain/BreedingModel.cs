namespace Tools.Api.Modules.Palworld.Breeding.Domain;

public enum Gender
{
    Male,
    Female
}

// Codes « Male » / « Female » : ceux de breeding.json, de la base et des paramètres d'URL.
public static class GenderCodes
{
    public static Gender? FromCode(string? code) => code switch
    {
        null => null,
        "Male" => Gender.Male,
        "Female" => Gender.Female,
        _ => throw new ArgumentException($"Code de sexe Palworld inconnu : {code}")
    };

    public static string? ToCode(Gender? gender) => gender switch
    {
        null => null,
        Gender.Male => "Male",
        _ => "Female"
    };
}

public enum BreedingRule
{
    Exception,
    Formula
}

public static class BreedingRuleCodes
{
    public static string ToCode(BreedingRule rule) => rule == BreedingRule.Exception ? "exception" : "formula";
}

public sealed record BreedingPal(
    long Id,
    string Tribe,
    string Name,
    int? CombiRank,
    int? CombiDuplicatePriority,
    bool IgnoreCombi);

// Combinaison fixe du jeu (breeding.json) : elle prime sur la formule. Un sexe absent vaut « peu importe ».
public sealed record BreedingExceptionEntry(
    long ParentAPalId,
    Gender? ParentAGender,
    long ParentBPalId,
    Gender? ParentBGender,
    long ChildPalId);

public sealed record FormulaDetails(int ParentARank, int ParentBRank, int TargetRank, int Distance);

public sealed record BreedingComputation(
    BreedingRule Rule,
    long ChildPalId,
    FormulaDetails? FormulaDetails,
    Gender? ExceptionParentAGender,
    Gender? ExceptionParentBGender)
{
    public static BreedingComputation Exception(long childPalId, Gender? parentAGender, Gender? parentBGender) =>
        new(BreedingRule.Exception, childPalId, null, parentAGender, parentBGender);

    public static BreedingComputation Formula(long childPalId, FormulaDetails formulaDetails) =>
        new(BreedingRule.Formula, childPalId, formulaDetails, null, null);
}

public sealed record BreedingPairResult(
    long ParentAPalId,
    Gender? ParentAGender,
    long ParentBPalId,
    Gender? ParentBGender,
    BreedingRule Rule,
    long ChildPalId,
    FormulaDetails? FormulaDetails);
