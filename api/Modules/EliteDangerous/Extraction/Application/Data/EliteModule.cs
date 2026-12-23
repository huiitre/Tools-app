namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

// Un module de vaisseau. Le symbole n'est pas unique (variantes « mercgear » d'une arme) : la clé est FdevId.
public sealed record EliteModule(
    long FdevId,
    string Symbol,
    string Category,
    string Name,
    string? Mount,
    string? Guidance,
    string? Ship,
    int? Class,
    string? Rating,
    string? Entitlement);
