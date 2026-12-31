using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Views;

// État Powerplay d'un système, le même en réponse à une recherche et en direct. State null : il n'a plus de Powerplay.
public sealed record PowerplaySystemView(
    long SystemAddress,
    string Name,
    double X,
    double Y,
    double Z,
    string? State,
    string? ControllingPower,
    IReadOnlyList<string> Powers,
    double? ControlProgress,
    long? Reinforcement,
    long? Undermining,
    IReadOnlyDictionary<string, double> ConflictProgress,
    bool? Anarchy,
    DateTime ObservedAt)
{
    public static PowerplaySystemView From(SystemPowerplay system) => new(
        system.SystemAddress,
        system.Name,
        system.X,
        system.Y,
        system.Z,
        system.State,
        system.ControllingPower,
        system.Powers,
        system.ControlProgress,
        system.Reinforcement,
        system.Undermining,
        system.ConflictProgress,
        system.Anarchy,
        system.ObservedAt);
}

// Origin : position d'où les distances sont comptées. OriginCheck null : un système est imposé, le départ ne compte pas.
public sealed record PowerplaySearchResultView(GalacticPosition Origin, OriginCheckView? OriginCheck, IReadOnlyList<PowerplaySystemView> Systems);

// Verdict : nom de l'OriginVerdict.
public sealed record OriginCheckView(string? SystemName, string Verdict, string? StationName)
{
    public static OriginCheckView From(OriginCheck check) => new(check.SystemName, check.Verdict.ToString(), check.StationName);
}
