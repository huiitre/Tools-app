using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Sync.Application.Services;

// Recharge les données de référence Elite depuis les fichiers de l'extracteur, en une seule transaction.
// Pas un use case sécurisé : l'extracteur l'appelle sans utilisateur, la route passe par SyncEliteReferenceDataUseCase.
// Ordre imposé : objets, modules, ingénieurs, recettes, puis liaisons, puis suppressions (les liaisons en dépendent).
public sealed class EliteReferenceSynchronizer(
    IEliteReferenceSource source,
    IEliteReferenceRepository repository,
    ITransactionManager transactionManager,
    ILogger<EliteReferenceSynchronizer> logger)
{
    public async Task<EliteReferenceSyncReport> Run()
    {
        var items = Guard(await source.FetchItems(), "items.json");
        var modules = Guard(await source.FetchModules(), "modules.json");
        var recipes = Guard(await source.FetchRecipes(), "recipes.json");
        var engineers = Guard(await source.FetchEngineers(), "engineers.json");
        var outfitting = await source.FetchOutfitting();

        await using var transaction = await transactionManager.BeginAsync();

        var itemCount = await Upsert(items, repository.UpsertItem);
        var textKeys = ModuleTextKeys.Of(modules);
        var moduleCount = await Upsert(modules, module => repository.UpsertModule(module, textKeys[module.FdevId]));

        var englishTexts = items.ToDictionary(item => item.Symbol, item => item.Name);
        foreach (var module in modules)
        {
            englishTexts[textKeys[module.FdevId]] = module.Name;
        }
        var textRows = await repository.ReplaceEnglishTexts(englishTexts);

        var outfittingCount = await Upsert(outfitting, repository.UpsertOutfitting);

        var engineerCount = await Upsert(engineers, repository.UpsertEngineer);
        // Un ingénieur cité par une recette mais absent d'engineers.json est créé par son seul nom (l'extracteur l'a signalé).
        var engineerNames = engineers.Select(engineer => engineer.Name)
            .Union(recipes.SelectMany(recipe => recipe.Engineers))
            .ToList();
        var knownBefore = await repository.EnsureEngineers([]);
        var engineerIds = await repository.EnsureEngineers(engineerNames);
        engineerCount = engineerCount with
        {
            Created = engineerCount.Created + engineerNames.Count(name => !knownBefore.ContainsKey(name))
        };

        var recipeIds = new List<long>();
        var recipesCreated = 0;
        var recipesUpdated = 0;
        var ingredients = new List<(long, RecipeIngredient)>();
        var recipeEngineers = new List<(long, long)>();
        var effects = new List<(long, int, RecipeEffect)>();
        var skipped = new List<string>();
        var symbols = items.Select(item => item.Symbol).ToHashSet();

        foreach (var recipe in recipes)
        {
            var (id, created, updated) = await repository.UpsertRecipe(recipe);
            recipeIds.Add(id);
            recipesCreated += created ? 1 : 0;
            recipesUpdated += updated ? 1 : 0;

            foreach (var ingredient in recipe.Ingredients)
            {
                if (symbols.Contains(ingredient.Symbol))
                {
                    ingredients.Add((id, ingredient));
                }
                else
                {
                    skipped.Add($"{ingredient.Symbol} ({recipe.Target} / {recipe.Name})");
                }
            }
            recipeEngineers.AddRange(recipe.Engineers.Distinct().Select(name => (id, engineerIds[name])));
            effects.AddRange(recipe.Effects.Select((effect, position) => (id, position, effect)));
        }

        var ingredientRows = await repository.ReplaceIngredients(ingredients);
        var engineerRows = await repository.ReplaceRecipeEngineers(recipeEngineers);
        var effectRows = await repository.ReplaceEffects(effects);

        var recipesDeleted = await repository.DeleteRecipesExcept(recipeIds);
        var engineersDeleted = await repository.DeleteEngineersExcept(engineerNames);
        itemCount = itemCount with { Deleted = await repository.DeleteItemsExcept([.. symbols]) };
        moduleCount = moduleCount with { Deleted = await repository.DeleteModulesExcept([.. modules.Select(module => module.FdevId)]) };

        // Fichier pas encore publié : l'équipement déjà en base reste en place.
        if (outfitting.Count > 0)
        {
            outfittingCount = outfittingCount with { Deleted = await repository.DeleteOutfittingExcept(outfitting) };
        }

        await transaction.CommitAsync();

        var report = new EliteReferenceSyncReport(
            itemCount,
            moduleCount,
            engineerCount with { Deleted = engineersDeleted },
            new EliteSyncCount(recipesCreated, recipesUpdated, recipesDeleted),
            outfittingCount,
            textRows,
            ingredientRows,
            engineerRows,
            effectRows,
            skipped);
        logger.LogInformation("Synchronisation des données de référence Elite : {Summary}", report.Summary());
        return report;
    }

    // Un fichier vide viderait sa table et emporterait les liaisons : une extraction ratée doit arrêter la synchro.
    private static List<T> Guard<T>(List<T> rows, string fileName) =>
        rows.Count > 0
            ? rows
            : throw AppException.Unavailable(
                "ELITE_REFERENCE_FILE_EMPTY",
                $"Le fichier {fileName} ne contient aucune entrée : synchronisation interrompue.");

    private static async Task<EliteSyncCount> Upsert<T>(List<T> rows, Func<T, Task<EliteUpsertOutcome>> upsert)
    {
        var created = 0;
        var updated = 0;
        foreach (var row in rows)
        {
            switch (await upsert(row))
            {
                case EliteUpsertOutcome.Created: created++; break;
                case EliteUpsertOutcome.Updated: updated++; break;
            }
        }
        return new EliteSyncCount(created, updated, 0);
    }
}
