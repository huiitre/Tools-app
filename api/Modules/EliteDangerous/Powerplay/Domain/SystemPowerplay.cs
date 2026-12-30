namespace Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

// État Powerplay d'un système, relevé par un joueur qui y est passé. ObservedAt : heure du jeu, en UTC.
public sealed record SystemPowerplay(
    long SystemAddress,
    string Name,
    double X,
    double Y,
    double Z,
    DateTime ObservedAt,
    string? State,
    string? ControllingPower,
    IReadOnlyList<string> Powers,
    double? ControlProgress,
    long? Reinforcement,
    long? Undermining,
    IReadOnlyDictionary<string, double> ConflictProgress)
{
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public bool HasPowerplay => State is not null;

    public DateOnly Day => DateOnly.FromDateTime(ObservedAt);

    // Relevé daté du futur (horloge du joueur déréglée) : gardé, il bloquerait toutes les mises à jour suivantes du système.
    public bool IsFromFuture(DateTime utcNow) => ObservedAt > utcNow + ClockTolerance;
}
