namespace Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

// Le système de départ convient-il à la recherche, sinon pourquoi.
public enum OriginVerdict
{
    Suitable,
    // Aucun relevé Powerplay : inhabité, ou jamais visité.
    Unknown,
    OtherObjective,
    OtherState,
    Anarchy,
    NoService,
    // Seule une base où l'on se bat a le service demandé.
    Fighting,
}

// StationName : la base où l'on se bat.
public sealed record OriginCheck(string? SystemName, OriginVerdict Verdict, string? StationName);

// Système de départ et ses stations qui ont le service demandé. FightingStation : l'une de celles où l'on se bat.
public sealed record OriginSystem(SystemPowerplay System, bool HasUsableStation, string? FightingStation);
