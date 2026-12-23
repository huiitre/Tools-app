using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;

// Fichiers publiés par l'extracteur Elite (items.json, modules.json, recipes.json).
public interface IEliteReferenceSource
{
    Task<List<EliteItem>> FetchItems();
    Task<List<EliteModule>> FetchModules();
    Task<List<EliteRecipe>> FetchRecipes();
}
