namespace Tools.Api.Modules.Dofus.Sync.Application.Ports;

public sealed record SyncItemTypeRow(long Id, long AssetId, long CategoryId, string Name);
public sealed record SyncItemRow(long Id, long AssetId, long ItemTypeId, string Name, long Level, string Description);
// Dates : tableau JSON tel qu'en base.
public sealed record SyncAlmanaxRow(long Id, long AssetId, string Name, string Description, string Dates, long? ItemId, long? ItemQuantity);
public sealed record SyncAreaRow(long Id, long AssetId, string Name);
public sealed record SyncSubareaRow(long Id, long AssetId, long AreaId, string Name);
public sealed record SyncMonsterRow(long Id, long AssetId, string Name, bool Boss);
public sealed record SyncBreedRow(long Id, long AssetId, string Name);
public sealed record SyncJobRow(long Id, long AssetId, string Name, long? IconId);
public sealed record RecipeLink(long ItemId, long IngredientId, long Quantity);
public sealed record ImageLink(long OwnerId, long IconId, bool X1, bool X2);
public sealed record MonsterLinks(long MonsterId, IReadOnlyCollection<long> SubareaIds, IReadOnlyCollection<long> ItemIds);
public sealed record BreedImage(long BreedId, string Sex, long IconId);
public sealed record WorkshopItemRef(long WorkshopItemId, long WorkshopId, string WorkshopName, long ItemId);
public sealed record WorkshopIngredientRow(long Id, long WorkshopItemId, long ItemId, long? ParentIngredientId);
public sealed record NewWorkshopIngredient(long WorkshopItemId, long ItemId, long? ParentIngredientId);

// Lectures et écritures de la synchronisation, toutes dans la transaction ouverte par le use case.
public interface IDofusSyncRepository
{
    Task<List<SyncItemTypeRow>> FindItemTypes(int gameVersionId);
    Task InsertItemType(int gameVersionId, long assetId, long categoryId, string name);
    Task UpdateItemType(long id, int gameVersionId, long assetId, long categoryId, string name);

    Task<List<SyncItemRow>> FindItems(int gameVersionId);
    Task<long> InsertItem(int gameVersionId, long assetId, long itemTypeId, string name, long level, string description);
    Task UpdateItem(long id, int gameVersionId, long assetId, long itemTypeId, string name, long level, string description);
    // Remplace les images des objets donnés, dans l'ordre de la liste.
    Task ReplaceItemImages(IReadOnlyList<ImageLink> images);

    Task<List<SyncAlmanaxRow>> FindAllAlmanax();
    Task InsertAlmanax(long assetId, string name, string description, string datesJson, long? itemId, long? itemQuantity);
    Task UpdateAlmanax(long id, string name, string description, string datesJson, long? itemId, long? itemQuantity);

    // Toutes les recettes des objets donnés sont supprimées puis réécrites dans l'ordre de la liste.
    Task ReplaceRecipes(IReadOnlyCollection<long> itemIds, IReadOnlyList<RecipeLink> recipes);
    // Ingrédients de chaque objet donné, dans l'ordre des recettes.
    Task<Dictionary<long, List<long>>> FindRecipeIngredients(IReadOnlyCollection<long> itemIds);

    Task<List<SyncAreaRow>> FindAreas(int gameVersionId);
    Task InsertArea(int gameVersionId, long assetId, string name);
    Task UpdateArea(long id, int gameVersionId, long assetId, string name);

    Task<List<SyncSubareaRow>> FindSubareas(int gameVersionId);
    Task InsertSubarea(int gameVersionId, long assetId, long areaId, string name);
    Task UpdateSubarea(long id, int gameVersionId, long assetId, long areaId, string name);

    Task<List<SyncMonsterRow>> FindMonsters(int gameVersionId);
    Task<long> InsertMonster(int gameVersionId, long assetId, string name, bool boss);
    Task UpdateMonster(long id, int gameVersionId, long assetId, string name, bool boss);
    Task ReplaceMonsterImages(IReadOnlyList<ImageLink> images);
    Task ReplaceMonsterLinks(IReadOnlyList<MonsterLinks> links);

    Task<List<SyncBreedRow>> FindBreeds(int gameVersionId);
    Task<long> InsertBreed(int gameVersionId, long assetId, string name);
    Task UpdateBreed(long id, string name);
    Task UpsertBreedImages(IReadOnlyList<BreedImage> images);

    Task<List<SyncJobRow>> FindJobs(int gameVersionId);
    Task InsertJob(int gameVersionId, long assetId, string name, long iconId);
    Task UpdateJob(long id, string name, long iconId);

    Task<List<WorkshopItemRef>> FindWorkshopItems(int gameVersionId);
    Task<List<WorkshopIngredientRow>> FindWorkshopIngredients(int gameVersionId);
    Task<Dictionary<long, string>> FindItemNames(IReadOnlyCollection<long> itemIds);
    Task DeleteWorkshopIngredients(IReadOnlyCollection<long> ingredientIds);
    Task InsertWorkshopIngredients(IReadOnlyList<NewWorkshopIngredient> ingredients);
}
