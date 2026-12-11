using System.Text.Json;
using Tools.Api.Modules.Dofus.Almanax.Domain;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;

namespace Tools.Api.Modules.Dofus.Sync.Application.Services;

// Étapes de la synchronisation, à appeler dans la transaction du use case et dans l'ordre :
// chaque étape résout ses liens sur ce que les précédentes ont écrit.
// Rien n'est supprimé, sauf les recettes (réécrites) et les liens des monstres (remplacés).
public sealed class DofusCatalogueSync(
    IDofusSyncRepository repository,
    IDofusImageChecker imageChecker,
    ILogger<DofusCatalogueSync> logger)
{
    public async Task<SyncReport> SyncItemTypes(int gameVersionId, List<ItemTypeSyncData> external)
    {
        var currentByAssetId = (await repository.FindItemTypes(gameVersionId)).ToDictionary(type => type.AssetId);
        List<string> created = [], updated = [];
        foreach (var ext in external)
        {
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                if (string.IsNullOrWhiteSpace(ext.Name)) throw new InvalidOperationException($"ITEM_TYPE_NAME_REQUIRED : type {ext.AssetId} sans nom.");
                await repository.InsertItemType(gameVersionId, ext.AssetId, ext.CategoryId, ext.Name);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\" categoryId={ext.CategoryId}");
                continue;
            }
            var nameChanged = existing.Name != ext.Name;
            var categoryChanged = existing.CategoryId != ext.CategoryId;
            if (!nameChanged && !categoryChanged) continue;
            await repository.UpdateItemType(existing.Id, gameVersionId, existing.AssetId, ext.CategoryId, KeepIfBlank(existing.Name, ext.Name));
            updated.Add($"assetId={ext.AssetId}"
                + (nameChanged ? $" name=\"{existing.Name}\" -> \"{ext.Name}\"" : "")
                + (categoryChanged ? $" categoryId={existing.CategoryId} -> {ext.CategoryId}" : ""));
        }
        return new SyncReport("item_types", "Item types", created, updated);
    }

    // Un objet d'un type inconnu est ignoré et signalé : il n'annule pas toute la synchronisation.
    public async Task<SyncReport> SyncItems(int gameVersionId, string gameVersionCode, List<DofusItemSyncData> external)
    {
        foreach (var duplicate in external.GroupBy(item => item.AssetId).Where(group => group.Count() > 1))
            logger.LogError("Objet en double dans les fichiers du jeu : assetId={AssetId} count={Count}", duplicate.Key, duplicate.Count());

        var currentByAssetId = (await repository.FindItems(gameVersionId)).ToDictionary(item => item.AssetId);
        var itemTypeIdByAssetId = (await repository.FindItemTypes(gameVersionId)).ToDictionary(type => type.AssetId, type => type.Id);
        List<string> created = [], updated = [], skipped = [];
        var imagesToRefresh = new List<(long ItemId, long IconId)>();

        foreach (var ext in external)
        {
            if (!itemTypeIdByAssetId.TryGetValue(ext.ItemTypeId, out var itemTypeId))
            {
                logger.LogWarning("Objet ignoré, type inconnu : assetId={AssetId} itemTypeId={ItemTypeId}", ext.AssetId, ext.ItemTypeId);
                skipped.Add($"assetId={ext.AssetId} name=\"{ext.Name}\" itemTypeId={ext.ItemTypeId} (type inconnu)");
                continue;
            }
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                if (string.IsNullOrWhiteSpace(ext.Name)) throw new InvalidOperationException($"ITEM_NAME_REQUIRED : objet {ext.AssetId} sans nom.");
                var id = await repository.InsertItem(gameVersionId, ext.AssetId, itemTypeId, ext.Name, ext.Level, ext.Description);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\" itemTypeId={itemTypeId} level={ext.Level} description=\"{ext.Description}\" iconId={ext.IconId}");
                imagesToRefresh.Add((id, ext.IconId));
                continue;
            }
            var nameChanged = existing.Name != ext.Name;
            var itemTypeChanged = existing.ItemTypeId != itemTypeId;
            var levelChanged = existing.Level != ext.Level;
            var descriptionChanged = existing.Description != ext.Description;
            if (!nameChanged && !itemTypeChanged && !levelChanged && !descriptionChanged) continue;

            await repository.UpdateItem(existing.Id, gameVersionId, existing.AssetId, itemTypeId, KeepIfBlank(existing.Name, ext.Name), ext.Level, ext.Description);
            // itemTypeId : ancien identifiant interne -> identifiant du jeu, comme l'écrivait l'API Java.
            updated.Add($"assetId={ext.AssetId}"
                + (nameChanged ? $" name: \"{existing.Name}\" -> \"{ext.Name}\"" : "")
                + (itemTypeChanged ? $" itemTypeId: {existing.ItemTypeId} -> {ext.ItemTypeId}" : "")
                + (levelChanged ? $" level: {existing.Level} -> {ext.Level}" : "")
                + (descriptionChanged ? $" description: \"{existing.Description}\" -> \"{ext.Description}\"" : ""));
            imagesToRefresh.Add((existing.Id, ext.IconId));
        }

        var availability = await imageChecker.ItemImages(imagesToRefresh.Select(image => image.IconId).Distinct().ToList(), gameVersionCode);
        await repository.ReplaceItemImages(imagesToRefresh
            .Select(image => new ImageLink(image.ItemId, image.IconId, availability[image.IconId].X1, availability[image.IconId].X2)).ToList());

        return new SyncReport("items", "Items", created, updated, skipped);
    }

    // La base garde la description convertie (balises en gras) : la comparaison se fait sur la version convertie.
    public async Task<SyncReport> SyncAlmanax(int gameVersionId, List<AlmanaxSyncData> external)
    {
        foreach (var duplicate in external.GroupBy(almanax => almanax.AssetId).Where(group => group.Count() > 1))
            logger.LogWarning("Almanax en double : assetId={AssetId} count={Count}", duplicate.Key, duplicate.Count());

        var currentByAssetId = (await repository.FindAllAlmanax()).ToDictionary(almanax => almanax.AssetId);
        var itemIdByAssetId = (await repository.FindItems(gameVersionId)).ToDictionary(item => item.AssetId, item => item.Id);
        List<string> created = [], updated = [];

        foreach (var ext in external)
        {
            long? itemId = ext.ItemId is { } assetId && itemIdByAssetId.TryGetValue(assetId, out var id) ? id : null;
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                await repository.InsertAlmanax(ext.AssetId, ext.Name, AlmanaxCalendar.ParseDescription(ext.Description), DatesJson(ext.Dates), itemId, ext.ItemQuantity);
                created.Add($"assetId={ext.AssetId} name={ext.Name} description={ext.Description} dates={JavaList(ext.Dates)} id={Text(itemId)}\n");
                continue;
            }
            var description = AlmanaxCalendar.ParseDescription(ext.Description);
            var existingDates = JsonSerializer.Deserialize<List<string>>(existing.Dates) ?? [];
            var nameChanged = existing.Name != ext.Name;
            var descriptionChanged = existing.Description != description;
            var datesChanged = !existingDates.SequenceEqual(ext.Dates);
            var itemIdChanged = existing.ItemId != itemId;
            var itemQuantityChanged = existing.ItemQuantity != ext.ItemQuantity;
            if (!nameChanged && !descriptionChanged && !datesChanged && !itemIdChanged && !itemQuantityChanged) continue;

            // Une valeur vide du jeu ne remplace pas celle de la base ; un almanax sans offrande fait échouer la synchro.
            var newItemId = itemId ?? existing.ItemId;
            var newItemQuantity = ext.ItemQuantity ?? existing.ItemQuantity;
            if (newItemId is null) throw new InvalidOperationException($"ALMANAX_ITEM_ID_REQUIRED : almanax {ext.AssetId} sans objet.");
            if (newItemQuantity is null) throw new InvalidOperationException($"ALMANAX_ITEM_QUANTITY_REQUIRED : almanax {ext.AssetId} sans quantité.");
            await repository.UpdateAlmanax(
                existing.Id,
                KeepIfBlank(existing.Name, ext.Name),
                string.IsNullOrWhiteSpace(ext.Description) ? existing.Description : description,
                DatesJson(ext.Dates.Count == 0 ? existingDates : ext.Dates),
                newItemId,
                newItemQuantity);
            updated.Add(
                $"id : {existing.Id}\nassetId : {ext.AssetId}\nname : {existing.Name} -> {ext.Name}\n"
                + $"description : {existing.Description} -> {description}\ndates : {JavaList(existingDates)} -> {JavaList(ext.Dates)}\n"
                + $"itemId : {Text(existing.ItemId)} -> {Text(itemId)}\nitemQuantity : {Text(existing.ItemQuantity)} -> {Text(ext.ItemQuantity)}\n");
        }
        return new SyncReport("almanax", "Almanax", created, updated);
    }

    // Toutes les recettes de la version sont supprimées puis réécrites ; chacune apparaît en ajout.
    public async Task<SyncReport> SyncRecipes(int gameVersionId, List<RecipeSyncData> external)
    {
        var items = await repository.FindItems(gameVersionId);
        var itemsByAssetId = new Dictionary<long, SyncItemRow>();
        foreach (var item in items) itemsByAssetId[item.AssetId] = item;

        var recipes = new List<RecipeLink>();
        foreach (var recipe in external)
        {
            if (!itemsByAssetId.TryGetValue(recipe.ItemId, out var parent))
            {
                logger.LogWarning("Recette ignorée, objet absent : assetId={AssetId}", recipe.ItemId);
                continue;
            }
            if (!itemsByAssetId.TryGetValue(recipe.IngredientId, out var ingredient))
            {
                logger.LogWarning("Recette ignorée, ingrédient absent : parentAssetId={ParentAssetId} ingredientAssetId={IngredientAssetId}", recipe.ItemId, recipe.IngredientId);
                continue;
            }
            recipes.Add(new RecipeLink(parent.Id, ingredient.Id, recipe.Quantity));
        }
        await repository.ReplaceRecipes(items.Select(item => item.Id).ToList(), recipes);

        return new SyncReport("recipes", "Recipes",
            recipes.Select(recipe => $"itemId={recipe.ItemId} ingredientId={recipe.IngredientId} quantity={recipe.Quantity}").ToList(), []);
    }

    public async Task<SyncReport> SyncAreas(int gameVersionId, List<AreaSyncData> external)
    {
        var currentByAssetId = (await repository.FindAreas(gameVersionId)).ToDictionary(area => area.AssetId);
        List<string> created = [], updated = [];
        foreach (var ext in external)
        {
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                await repository.InsertArea(gameVersionId, ext.AssetId, ext.Name);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\"");
                continue;
            }
            if (existing.Name == ext.Name) continue;
            await repository.UpdateArea(existing.Id, gameVersionId, existing.AssetId, KeepIfBlank(existing.Name, ext.Name));
            updated.Add($"assetId={ext.AssetId} name=\"{existing.Name}\"->\"{ext.Name}\"");
        }
        return new SyncReport("areas", "Areas", created, updated);
    }

    // Une sous-zone dont la zone est inconnue est ignorée ; une sous-zone existante n'est mise à jour que si son nom change.
    public async Task<SyncReport> SyncSubareas(int gameVersionId, List<SubareaSyncData> external)
    {
        var currentByAssetId = (await repository.FindSubareas(gameVersionId)).ToDictionary(subarea => subarea.AssetId);
        var areaIdByAssetId = (await repository.FindAreas(gameVersionId)).ToDictionary(area => area.AssetId, area => area.Id);
        List<string> created = [], updated = [];
        foreach (var ext in external)
        {
            if (!areaIdByAssetId.TryGetValue(ext.AreaId, out var areaId)) continue;
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                await repository.InsertSubarea(gameVersionId, ext.AssetId, areaId, ext.Name);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\" areaId={areaId}");
                continue;
            }
            if (existing.Name == ext.Name) continue;
            await repository.UpdateSubarea(existing.Id, gameVersionId, existing.AssetId, areaId, KeepIfBlank(existing.Name, ext.Name));
            updated.Add($"assetId={ext.AssetId} name=\"{existing.Name}\"->\"{ext.Name}\"");
        }
        return new SyncReport("subareas", "Subareas", created, updated);
    }

    // Images, sous-zones et drops de chaque monstre sont remplacés à chaque passe, modifié ou non.
    public async Task<SyncReport> SyncMonsters(int gameVersionId, List<MonsterSyncData> external)
    {
        var currentByAssetId = (await repository.FindMonsters(gameVersionId)).ToDictionary(monster => monster.AssetId);
        var subareaIdByAssetId = (await repository.FindSubareas(gameVersionId)).ToDictionary(subarea => subarea.AssetId, subarea => subarea.Id);
        var itemIdByAssetId = (await repository.FindItems(gameVersionId)).ToDictionary(item => item.AssetId, item => item.Id);
        var availability = await imageChecker.MonsterImages(external.Select(monster => monster.IconId).Distinct().ToList());
        List<string> created = [], updated = [];
        List<ImageLink> images = [];
        List<MonsterLinks> links = [];

        foreach (var ext in external)
        {
            var subareaIds = ext.SubareaIds.Where(subareaIdByAssetId.ContainsKey).Select(assetId => subareaIdByAssetId[assetId]).ToHashSet();
            var itemIds = ext.ItemIds.Where(itemIdByAssetId.ContainsKey).Select(assetId => itemIdByAssetId[assetId]).ToHashSet();
            long monsterId;
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                monsterId = await repository.InsertMonster(gameVersionId, ext.AssetId, ext.Name, ext.Boss);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\" iconId={ext.IconId}" + (ext.Boss ? " boss" : ""));
            }
            else
            {
                monsterId = existing.Id;
                var nameChanged = existing.Name != ext.Name;
                var bossChanged = existing.Boss != ext.Boss;
                if (nameChanged || bossChanged)
                {
                    await repository.UpdateMonster(existing.Id, gameVersionId, existing.AssetId, KeepIfBlank(existing.Name, ext.Name), ext.Boss);
                    updated.Add($"assetId={ext.AssetId}"
                        + (nameChanged ? $" name=\"{existing.Name}\" -> \"{ext.Name}\"" : "")
                        + (bossChanged ? $" boss={JavaBool(existing.Boss)} -> {JavaBool(ext.Boss)}" : ""));
                }
            }
            images.Add(new ImageLink(monsterId, ext.IconId, availability[ext.IconId].X1, availability[ext.IconId].X2));
            links.Add(new MonsterLinks(monsterId, subareaIds, itemIds));
        }
        await repository.ReplaceMonsterImages(images);
        await repository.ReplaceMonsterLinks(links);
        return new SyncReport("monsters", "Monsters", created, updated);
    }

    // Une tête de classe dont l'image manque n'est pas enregistrée.
    public async Task<SyncReport> SyncBreeds(int gameVersionId, List<BreedSyncData> external)
    {
        var currentByAssetId = (await repository.FindBreeds(gameVersionId)).ToDictionary(breed => breed.AssetId);
        var existingHeads = await imageChecker.ExistingBreedHeads(external.SelectMany(breed => new[] { breed.MaleHeadIconId, breed.FemaleHeadIconId }).Distinct().ToList());
        List<string> created = [], updated = [];
        List<BreedImage> images = [];
        foreach (var ext in external)
        {
            long breedId;
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                breedId = await repository.InsertBreed(gameVersionId, ext.AssetId, ext.Name);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\"");
            }
            else
            {
                breedId = existing.Id;
                if (existing.Name != ext.Name)
                {
                    await repository.UpdateBreed(existing.Id, KeepIfBlank(existing.Name, ext.Name));
                    updated.Add($"assetId={ext.AssetId} name=\"{existing.Name}\" -> \"{ext.Name}\"");
                }
            }
            if (existingHeads.Contains(ext.MaleHeadIconId)) images.Add(new BreedImage(breedId, "MALE", ext.MaleHeadIconId));
            if (existingHeads.Contains(ext.FemaleHeadIconId)) images.Add(new BreedImage(breedId, "FEMALE", ext.FemaleHeadIconId));
        }
        await repository.UpsertBreedImages(images);
        return new SyncReport("breeds", "Breeds", created, updated);
    }

    public async Task<SyncReport> SyncJobs(int gameVersionId, List<JobSyncData> external)
    {
        var currentByAssetId = (await repository.FindJobs(gameVersionId)).ToDictionary(job => job.AssetId);
        List<string> created = [], updated = [];
        foreach (var ext in external)
        {
            if (!currentByAssetId.TryGetValue(ext.AssetId, out var existing))
            {
                await repository.InsertJob(gameVersionId, ext.AssetId, ext.Name, ext.IconId);
                created.Add($"assetId={ext.AssetId} name=\"{ext.Name}\" iconId={ext.IconId}");
                continue;
            }
            if (existing.Name == ext.Name && existing.IconId == ext.IconId) continue;
            await repository.UpdateJob(existing.Id, KeepIfBlank(existing.Name, ext.Name), ext.IconId);
            updated.Add($"assetId={ext.AssetId} name=\"{existing.Name}\" iconId={Text(existing.IconId)} -> name=\"{ext.Name}\" iconId={ext.IconId}");
        }
        return new SyncReport("jobs", "Jobs", created, updated);
    }

    // Un nom vide venu du jeu ne remplace jamais celui de la base.
    private static string KeepIfBlank(string current, string incoming) => string.IsNullOrWhiteSpace(incoming) ? current : incoming;

    private static string DatesJson(List<string> dates) => JsonSerializer.Serialize(dates);

    // Formats d'affichage du rapport repris de l'API Java (listes « [a, b] », valeurs absentes « null »).
    private static string JavaList(List<string> values) => "[" + string.Join(", ", values) + "]";
    private static string Text(long? value) => value?.ToString() ?? "null";
    private static string JavaBool(bool value) => value ? "true" : "false";
}
