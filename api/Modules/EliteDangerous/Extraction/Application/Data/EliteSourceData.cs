using Tools.Api.Modules.Core.Extractors.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

// Ce qu'une source apporte, ramené au format commun ; une liste vide veut dire « cette source n'en a pas ».
// RawFiles : les fichiers tels que reçus, gardés dans sources/<code>. Warnings : ce que la source n'a pas pu lire proprement.
public sealed record EliteSourceData(
    IReadOnlyList<EliteItem> Items,
    IReadOnlyList<EliteModule> Modules,
    IReadOnlyList<EliteRecipe> Recipes,
    IReadOnlyList<EliteEngineer> Engineers,
    IReadOnlyList<EliteRecipeCodes> RecipeCodes,
    IReadOnlyList<ExtractedFile> RawFiles,
    IReadOnlyList<string> Warnings)
{
    // Caractéristiques chiffrées des vaisseaux et des modules ; vide pour les sources qui n'en ont pas.
    public IReadOnlyList<EliteOutfittingEntry> Outfitting { get; init; } = [];
}
