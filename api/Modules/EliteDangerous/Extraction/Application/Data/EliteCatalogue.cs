namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

// Résultat de la fusion de toutes les sources : ce que l'extracteur publie.
public sealed record EliteCatalogue(
    IReadOnlyList<EliteItem> Items,
    IReadOnlyList<EliteModule> Modules,
    IReadOnlyList<EliteRecipe> Recipes,
    IReadOnlyList<EliteEngineer> Engineers,
    IReadOnlyList<EliteOutfittingEntry> Outfitting);
