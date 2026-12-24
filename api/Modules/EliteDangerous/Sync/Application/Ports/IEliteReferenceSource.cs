using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;

// Fichiers publiés par l'extracteur Elite (items, modules, recettes, ingénieurs).
public interface IEliteReferenceSource
{
    Task<List<EliteItem>> FetchItems();
    Task<List<EliteModule>> FetchModules();
    Task<List<EliteRecipe>> FetchRecipes();
    Task<List<EliteEngineer>> FetchEngineers();

    // Vide tant que l'extracteur n'a pas publié ce fichier.
    Task<List<EliteOutfittingEntry>> FetchOutfitting();
}
