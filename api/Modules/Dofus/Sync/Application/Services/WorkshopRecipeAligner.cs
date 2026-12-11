using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;

namespace Tools.Api.Modules.Dofus.Sync.Application.Services;

// Les ateliers copient la recette à l'ajout d'un objet : après une synchro qui la change, chaque niveau
// existant (ingrédients directs, et ceux d'un ingrédient que l'utilisateur crafte) est réaligné sur la
// recette actuelle. Aucun niveau n'est créé ; les quantités obtenues des ingrédients conservés ne bougent pas.
public sealed class WorkshopRecipeAligner(IDofusSyncRepository repository, ILogger<WorkshopRecipeAligner> logger)
{
    private sealed record Change(WorkshopItemRef WorkshopItem, long ParentItemId, List<long> Removed, List<long> Added);

    public async Task<SyncReport> Align(int gameVersionId)
    {
        var workshopItems = await repository.FindWorkshopItems(gameVersionId);
        var ingredients = await repository.FindWorkshopIngredients(gameVersionId);
        var recipes = await repository.FindRecipeIngredients(workshopItems.Select(item => item.ItemId).Concat(ingredients.Select(ingredient => ingredient.ItemId)).Distinct().ToList());

        var ingredientsById = ingredients.ToDictionary(ingredient => ingredient.Id);
        var rootsByWorkshopItem = ingredients.Where(ingredient => ingredient.ParentIngredientId is null)
            .GroupBy(ingredient => ingredient.WorkshopItemId).ToDictionary(group => group.Key, group => group.ToList());
        var childrenByParent = ingredients.Where(ingredient => ingredient.ParentIngredientId is not null)
            .GroupBy(ingredient => ingredient.ParentIngredientId!.Value).ToList();

        var deleted = new HashSet<long>();
        var toInsert = new List<NewWorkshopIngredient>();
        var changes = new List<Change>();

        foreach (var workshopItem in workshopItems)
            AlignLevel(workshopItem, null, workshopItem.ItemId, rootsByWorkshopItem.GetValueOrDefault(workshopItem.WorkshopItemId) ?? [], recipes, deleted, toInsert, changes);

        // Niveaux craftés, du moins profond au plus profond : un niveau sous un ingrédient supprimé est ignoré.
        var workshopItemsById = workshopItems.ToDictionary(workshopItem => workshopItem.WorkshopItemId);
        foreach (var level in childrenByParent.OrderBy(level => Depth(ingredientsById.GetValueOrDefault(level.Key), ingredientsById)))
        {
            if (!ingredientsById.TryGetValue(level.Key, out var parent) || IsDeleted(parent, ingredientsById, deleted)) continue;
            AlignLevel(workshopItemsById[parent.WorkshopItemId], parent.Id, parent.ItemId, level.ToList(), recipes, deleted, toInsert, changes);
        }

        await repository.DeleteWorkshopIngredients(deleted.ToList());
        await repository.InsertWorkshopIngredients(toInsert);
        logger.LogInformation("Ateliers réalignés sur les recettes : {Levels} niveau(x) modifié(s), {Deleted} ingrédient(s) supprimé(s), {Added} ajouté(s)",
            changes.Count, deleted.Count, toInsert.Count);

        return new SyncReport("workshops", "Ateliers", [], await Describe(changes));
    }

    private static void AlignLevel(
        WorkshopItemRef workshopItem,
        long? parentIngredientId,
        long parentItemId,
        List<WorkshopIngredientRow> children,
        Dictionary<long, List<long>> recipes,
        HashSet<long> deleted,
        List<NewWorkshopIngredient> toInsert,
        List<Change> changes)
    {
        var recipe = recipes.GetValueOrDefault(parentItemId) ?? [];
        var removed = new List<long>();
        var present = new HashSet<long>();
        foreach (var child in children)
        {
            if (recipe.Contains(child.ItemId)) present.Add(child.ItemId);
            else
            {
                deleted.Add(child.Id);
                if (!removed.Contains(child.ItemId)) removed.Add(child.ItemId);
            }
        }
        var added = new List<long>();
        foreach (var ingredientId in recipe.Distinct())
        {
            if (present.Contains(ingredientId)) continue;
            toInsert.Add(new NewWorkshopIngredient(workshopItem.WorkshopItemId, ingredientId, parentIngredientId));
            added.Add(ingredientId);
        }
        if (removed.Count > 0 || added.Count > 0) changes.Add(new Change(workshopItem, parentItemId, removed, added));
    }

    private static int Depth(WorkshopIngredientRow? ingredient, Dictionary<long, WorkshopIngredientRow> ingredientsById)
    {
        var depth = 0;
        for (var current = ingredient; current?.ParentIngredientId is { } parentId; current = ingredientsById.GetValueOrDefault(parentId)) depth++;
        return depth;
    }

    private static bool IsDeleted(WorkshopIngredientRow ingredient, Dictionary<long, WorkshopIngredientRow> ingredientsById, HashSet<long> deleted)
    {
        for (WorkshopIngredientRow? current = ingredient; current is not null;
             current = current.ParentIngredientId is { } parentId ? ingredientsById.GetValueOrDefault(parentId) : null)
        {
            if (deleted.Contains(current.Id)) return true;
        }
        return false;
    }

    private async Task<List<string>> Describe(List<Change> changes)
    {
        var names = await repository.FindItemNames(changes.SelectMany(change => change.Removed.Concat(change.Added).Append(change.ParentItemId)).Distinct().ToList());
        string Name(long id) => names.GetValueOrDefault(id) ?? "#" + id;
        return changes.Select(change =>
            $"atelier=\"{change.WorkshopItem.WorkshopName}\" (#{change.WorkshopItem.WorkshopId}) {Name(change.ParentItemId)} :"
            + string.Concat(change.Removed.Select(id => " - " + Name(id)))
            + string.Concat(change.Added.Select(id => " + " + Name(id)))).ToList();
    }
}
