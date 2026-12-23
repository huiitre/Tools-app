namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

// Ingénieur, clé : son nom. FdevId = EngineerID du journal ; X, Y, Z = coordonnées galactiques du système (al).
public sealed record EliteEngineer(
    string Name,
    long? FdevId,
    string? System,
    long? SystemAddress,
    long? MarketId,
    string? Base,
    string? Body,
    double? X,
    double? Y,
    double? Z,
    string? Discovery,
    string? Meeting,
    string? Unlock,
    string? Reputation,
    bool? PermitRequired,
    bool? Odyssey);
