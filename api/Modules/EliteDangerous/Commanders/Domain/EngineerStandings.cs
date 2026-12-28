namespace Tools.Api.Modules.EliteDangerous.Commanders.Domain;

// Progress : une valeur d'EngineerProgress ; Rank seulement une fois débloqué.
public sealed record EngineerStanding(long EngineerId, string Name, string Progress, int? Rank, int? RankProgress);

// Relation avec un ingénieur, telle que le journal l'écrit.
public static class EngineerProgress
{
    public const string Known = "Known";
    public const string Invited = "Invited";
    public const string Acquainted = "Acquainted";
    public const string Unlocked = "Unlocked";
    public const string Barred = "Barred";
}

public sealed record EngineerStandings(List<EngineerStanding> Engineers, DateTime At);
