using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;

// Ce que l'écriture d'une ligne a réellement changé.
public enum EliteUpsertOutcome
{
    Unchanged,
    Created,
    Updated
}

// Écriture des données de référence, toujours dans la transaction ouverte par la synchro.
public interface IEliteReferenceRepository
{
    // name_fr n'est jamais écrit : il vient du journal, pas de l'extracteur.
    Task<EliteUpsertOutcome> UpsertItem(EliteItem item);
    Task<int> DeleteItemsExcept(IReadOnlyCollection<string> symbols);

    Task<EliteUpsertOutcome> UpsertModule(EliteModule module);
    Task<int> DeleteModulesExcept(IReadOnlyCollection<long> fdevIds);

    Task<EliteUpsertOutcome> UpsertOutfitting(EliteOutfittingEntry entry);
    Task<int> DeleteOutfittingExcept(IReadOnlyCollection<EliteOutfittingEntry> entries);

    Task<EliteUpsertOutcome> UpsertEngineer(EliteEngineer engineer);

    // Crée les ingénieurs manquants, puis rend l'identifiant de tous les ingénieurs connus.
    Task<Dictionary<string, long>> EnsureEngineers(IReadOnlyCollection<string> names);
    Task<int> DeleteEngineersExcept(IReadOnlyCollection<string> names);

    // Une recette n'a que sa clé naturelle : elle est créée ou retrouvée, jamais modifiée.
    Task<(long Id, bool Created, bool Updated)> UpsertRecipe(EliteRecipe recipe);
    Task<int> DeleteRecipesExcept(IReadOnlyCollection<long> ids);

    // Réécritures en bloc des liaisons : purge puis insertion.
    Task<int> ReplaceIngredients(IReadOnlyCollection<(long RecipeId, RecipeIngredient Ingredient)> ingredients);
    Task<int> ReplaceRecipeEngineers(IReadOnlyCollection<(long RecipeId, long EngineerId)> links);
    Task<int> ReplaceEffects(IReadOnlyCollection<(long RecipeId, int Position, RecipeEffect Effect)> effects);
}
