namespace Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

// État Powerplay d'un système, relevé par un joueur qui y est passé. ObservedAt : heure du jeu, en UTC. Anarchy null : inconnu.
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
    IReadOnlyDictionary<string, double> ConflictProgress,
    bool? Anarchy)
{
    public bool HasPowerplay => State is not null;

    public DateOnly Day => DateOnly.FromDateTime(ObservedAt);
}
