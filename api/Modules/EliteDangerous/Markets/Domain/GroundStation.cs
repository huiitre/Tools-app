namespace Tools.Api.Modules.EliteDangerous.Markets.Domain;

// Stations posées sur un astre, d'après leur StationType. Type inconnu : considérée dans l'espace.
public static class GroundStation
{
    public static readonly IReadOnlyList<string> Types = ["OnFootSettlement", "CraterOutpost", "CraterPort", "SurfaceStation"];

    public static bool Is(string? type) => type is not null && Types.Contains(type);
}
