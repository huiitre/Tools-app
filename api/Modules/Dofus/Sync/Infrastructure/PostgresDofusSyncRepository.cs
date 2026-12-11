using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;

namespace Tools.Api.Modules.Dofus.Sync.Infrastructure;

// Tout passe par la transaction ouverte par le use case, lectures comprises : chaque étape doit voir
// ce que les précédentes viennent d'écrire. Les insertions en lot gardent l'ordre de la liste.
public sealed class PostgresDofusSyncRepository(PostgresSession session) : IDofusSyncRepository
{
    public async Task<List<SyncItemTypeRow>> FindItemTypes(int gameVersionId) =>
        (await Query<SyncItemTypeRow>(
            "SELECT id::bigint AS Id, asset_id::bigint AS AssetId, category_id::bigint AS CategoryId, name FROM tools_dofus.item_type WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task InsertItemType(int gameVersionId, long assetId, long categoryId, string name) =>
        Execute("INSERT INTO tools_dofus.item_type (asset_id, game_version_id, category_id, name) VALUES (@AssetId, @GameVersionId, @CategoryId, @Name)",
            new { AssetId = assetId, GameVersionId = gameVersionId, CategoryId = categoryId, Name = name });

    public Task UpdateItemType(long id, int gameVersionId, long assetId, long categoryId, string name) =>
        Execute("""
            UPDATE tools_dofus.item_type SET asset_id = @AssetId, game_version_id = @GameVersionId, category_id = @CategoryId, name = @Name
            WHERE id = @Id AND game_version_id = @GameVersionId
            """,
            new { Id = id, AssetId = assetId, GameVersionId = gameVersionId, CategoryId = categoryId, Name = name });

    public async Task<List<SyncItemRow>> FindItems(int gameVersionId) =>
        (await Query<SyncItemRow>(
            "SELECT id, asset_id::bigint AS AssetId, item_type_id::bigint AS ItemTypeId, name, level::bigint AS Level, COALESCE(description, '') AS Description FROM tools_dofus.item WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task<long> InsertItem(int gameVersionId, long assetId, long itemTypeId, string name, long level, string description) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO tools_dofus.item (asset_id, game_version_id, item_type_id, name, level, description)
            VALUES (@AssetId, @GameVersionId, @ItemTypeId, @Name, @Level, @Description)
            RETURNING id
            """,
            new { AssetId = assetId, GameVersionId = gameVersionId, ItemTypeId = itemTypeId, Name = name, Level = level, Description = description },
            session.Transaction));

    public Task UpdateItem(long id, int gameVersionId, long assetId, long itemTypeId, string name, long level, string description) =>
        Execute("""
            UPDATE tools_dofus.item
            SET asset_id = @AssetId, game_version_id = @GameVersionId, item_type_id = @ItemTypeId, name = @Name, level = @Level, description = @Description
            WHERE id = @Id AND game_version_id = @GameVersionId
            """,
            new { Id = id, AssetId = assetId, GameVersionId = gameVersionId, ItemTypeId = itemTypeId, Name = name, Level = level, Description = description });

    public Task ReplaceItemImages(IReadOnlyList<ImageLink> images) => ReplaceImages("item_image", "item_id", images);

    public async Task<List<SyncAlmanaxRow>> FindAllAlmanax() =>
        (await Query<SyncAlmanaxRow>("""
            SELECT id, asset_id::bigint AS AssetId, name, description, dates::text AS Dates,
                   item_id AS ItemId, item_quantity::bigint AS ItemQuantity
            FROM tools_dofus.almanax
            """, null)).ToList();

    public Task InsertAlmanax(long assetId, string name, string description, string datesJson, long? itemId, long? itemQuantity) =>
        Execute("""
            INSERT INTO tools_dofus.almanax (asset_id, name, description, dates, item_id, item_quantity)
            VALUES (@AssetId, @Name, @Description, @Dates::jsonb, @ItemId, @ItemQuantity)
            """,
            new { AssetId = assetId, Name = name, Description = description, Dates = datesJson, ItemId = itemId, ItemQuantity = itemQuantity });

    public Task UpdateAlmanax(long id, string name, string description, string datesJson, long? itemId, long? itemQuantity) =>
        Execute("""
            UPDATE tools_dofus.almanax
            SET name = @Name, description = @Description, dates = @Dates::jsonb, item_id = @ItemId, item_quantity = @ItemQuantity
            WHERE id = @Id
            """,
            new { Id = id, Name = name, Description = description, Dates = datesJson, ItemId = itemId, ItemQuantity = itemQuantity });

    public async Task ReplaceRecipes(IReadOnlyCollection<long> itemIds, IReadOnlyList<RecipeLink> recipes)
    {
        await Execute("DELETE FROM tools_dofus.recipe WHERE item_id = ANY(@ItemIds)", new { ItemIds = itemIds.ToArray() });
        await Execute("""
            INSERT INTO tools_dofus.recipe (item_id, ingredient_id, quantity)
            SELECT item_id, ingredient_id, quantity
            FROM unnest(@ItemIds, @IngredientIds, @Quantities) WITH ORDINALITY AS r(item_id, ingredient_id, quantity, position)
            ORDER BY position
            """,
            new
            {
                ItemIds = recipes.Select(recipe => recipe.ItemId).ToArray(),
                IngredientIds = recipes.Select(recipe => recipe.IngredientId).ToArray(),
                Quantities = recipes.Select(recipe => recipe.Quantity).ToArray(),
            });
    }

    public async Task<Dictionary<long, List<long>>> FindRecipeIngredients(IReadOnlyCollection<long> itemIds)
    {
        var rows = await Query<(long ItemId, long IngredientId)>(
            "SELECT item_id, ingredient_id FROM tools_dofus.recipe WHERE item_id = ANY(@ItemIds) ORDER BY id",
            new { ItemIds = itemIds.ToArray() });
        return rows.GroupBy(row => row.ItemId).ToDictionary(group => group.Key, group => group.Select(row => row.IngredientId).ToList());
    }

    public async Task<List<SyncAreaRow>> FindAreas(int gameVersionId) =>
        (await Query<SyncAreaRow>("SELECT id, asset_id AS AssetId, name FROM tools_dofus.area WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task InsertArea(int gameVersionId, long assetId, string name) =>
        Execute("INSERT INTO tools_dofus.area (asset_id, game_version_id, name) VALUES (@AssetId, @GameVersionId, @Name)",
            new { AssetId = assetId, GameVersionId = gameVersionId, Name = name });

    public Task UpdateArea(long id, int gameVersionId, long assetId, string name) =>
        Execute("UPDATE tools_dofus.area SET asset_id = @AssetId, game_version_id = @GameVersionId, name = @Name WHERE id = @Id",
            new { Id = id, AssetId = assetId, GameVersionId = gameVersionId, Name = name });

    public async Task<List<SyncSubareaRow>> FindSubareas(int gameVersionId) =>
        (await Query<SyncSubareaRow>("SELECT id, asset_id AS AssetId, area_id AS AreaId, name FROM tools_dofus.subarea WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task InsertSubarea(int gameVersionId, long assetId, long areaId, string name) =>
        Execute("INSERT INTO tools_dofus.subarea (asset_id, game_version_id, area_id, name) VALUES (@AssetId, @GameVersionId, @AreaId, @Name)",
            new { AssetId = assetId, GameVersionId = gameVersionId, AreaId = areaId, Name = name });

    public Task UpdateSubarea(long id, int gameVersionId, long assetId, long areaId, string name) =>
        Execute("UPDATE tools_dofus.subarea SET asset_id = @AssetId, game_version_id = @GameVersionId, area_id = @AreaId, name = @Name WHERE id = @Id",
            new { Id = id, AssetId = assetId, GameVersionId = gameVersionId, AreaId = areaId, Name = name });

    public async Task<List<SyncMonsterRow>> FindMonsters(int gameVersionId) =>
        (await Query<SyncMonsterRow>("SELECT id, asset_id AS AssetId, name, is_boss AS Boss FROM tools_dofus.monster WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task<long> InsertMonster(int gameVersionId, long assetId, string name, bool boss) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO tools_dofus.monster (asset_id, game_version_id, name, is_boss) VALUES (@AssetId, @GameVersionId, @Name, @Boss) RETURNING id",
            new { AssetId = assetId, GameVersionId = gameVersionId, Name = name, Boss = boss },
            session.Transaction));

    public Task UpdateMonster(long id, int gameVersionId, long assetId, string name, bool boss) =>
        Execute("UPDATE tools_dofus.monster SET asset_id = @AssetId, game_version_id = @GameVersionId, name = @Name, is_boss = @Boss WHERE id = @Id",
            new { Id = id, AssetId = assetId, GameVersionId = gameVersionId, Name = name, Boss = boss });

    public Task ReplaceMonsterImages(IReadOnlyList<ImageLink> images) => ReplaceImages("monster_image", "monster_id", images);

    public async Task ReplaceMonsterLinks(IReadOnlyList<MonsterLinks> links)
    {
        var monsterIds = links.Select(link => link.MonsterId).ToArray();
        await Execute("DELETE FROM tools_dofus.monster_subarea WHERE monster_id = ANY(@MonsterIds)", new { MonsterIds = monsterIds });
        await Execute("DELETE FROM tools_dofus.monster_drop WHERE monster_id = ANY(@MonsterIds)", new { MonsterIds = monsterIds });
        var subareas = links.SelectMany(link => link.SubareaIds.Select(subareaId => (link.MonsterId, subareaId))).ToList();
        var drops = links.SelectMany(link => link.ItemIds.Select(itemId => (link.MonsterId, itemId))).ToList();
        await Execute("INSERT INTO tools_dofus.monster_subarea (monster_id, subarea_id) SELECT * FROM unnest(@MonsterIds, @SubareaIds)",
            new { MonsterIds = subareas.Select(link => link.MonsterId).ToArray(), SubareaIds = subareas.Select(link => link.subareaId).ToArray() });
        await Execute("INSERT INTO tools_dofus.monster_drop (monster_id, item_id) SELECT * FROM unnest(@MonsterIds, @ItemIds)",
            new { MonsterIds = drops.Select(link => link.MonsterId).ToArray(), ItemIds = drops.Select(link => link.itemId).ToArray() });
    }

    public async Task<List<SyncBreedRow>> FindBreeds(int gameVersionId) =>
        (await Query<SyncBreedRow>("SELECT id, asset_id AS AssetId, name FROM tools_dofus.breed WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task<long> InsertBreed(int gameVersionId, long assetId, string name) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO tools_dofus.breed (asset_id, game_version_id, name) VALUES (@AssetId, @GameVersionId, @Name) RETURNING id",
            new { AssetId = assetId, GameVersionId = gameVersionId, Name = name },
            session.Transaction));

    public Task UpdateBreed(long id, string name) =>
        Execute("UPDATE tools_dofus.breed SET name = @Name WHERE id = @Id", new { Id = id, Name = name });

    public Task UpsertBreedImages(IReadOnlyList<BreedImage> images) =>
        Execute("""
            INSERT INTO tools_dofus.breed_image (breed_id, sex, icon_id)
            SELECT breed_id, sex, icon_id
            FROM unnest(@BreedIds, @Sexes, @IconIds) WITH ORDINALITY AS b(breed_id, sex, icon_id, position)
            ORDER BY position
            ON CONFLICT (breed_id, sex) DO UPDATE SET icon_id = EXCLUDED.icon_id
            """,
            new
            {
                BreedIds = images.Select(image => image.BreedId).ToArray(),
                Sexes = images.Select(image => image.Sex).ToArray(),
                IconIds = images.Select(image => (int)image.IconId).ToArray(),
            });

    public async Task<List<SyncJobRow>> FindJobs(int gameVersionId) =>
        (await Query<SyncJobRow>("SELECT id, asset_id AS AssetId, name, icon_id::bigint AS IconId FROM tools_dofus.job WHERE game_version_id = @GameVersionId",
            new { GameVersionId = gameVersionId })).ToList();

    public Task InsertJob(int gameVersionId, long assetId, string name, long iconId) =>
        Execute("INSERT INTO tools_dofus.job (asset_id, game_version_id, name, icon_id) VALUES (@AssetId, @GameVersionId, @Name, @IconId)",
            new { AssetId = assetId, GameVersionId = gameVersionId, Name = name, IconId = iconId });

    public Task UpdateJob(long id, string name, long iconId) =>
        Execute("UPDATE tools_dofus.job SET name = @Name, icon_id = @IconId WHERE id = @Id", new { Id = id, Name = name, IconId = iconId });

    public async Task<List<WorkshopItemRef>> FindWorkshopItems(int gameVersionId) =>
        (await Query<WorkshopItemRef>("""
            SELECT wi.id AS WorkshopItemId, w.id AS WorkshopId, w.name AS WorkshopName, wi.item_id AS ItemId
            FROM tools_dofus.workshop_item wi
            JOIN tools_dofus.workshop w ON w.id = wi.workshop_id
            WHERE w.game_version_id = @GameVersionId
            ORDER BY w.id, wi.id
            """, new { GameVersionId = gameVersionId })).ToList();

    public async Task<List<WorkshopIngredientRow>> FindWorkshopIngredients(int gameVersionId) =>
        (await Query<WorkshopIngredientRow>("""
            SELECT wii.id, wii.workshop_item_id AS WorkshopItemId, wii.item_id AS ItemId, wii.parent_ingredient_id AS ParentIngredientId
            FROM tools_dofus.workshop_item_ingredient wii
            JOIN tools_dofus.workshop_item wi ON wi.id = wii.workshop_item_id
            JOIN tools_dofus.workshop w ON w.id = wi.workshop_id
            WHERE w.game_version_id = @GameVersionId
            ORDER BY wii.id
            """, new { GameVersionId = gameVersionId })).ToList();

    public async Task<Dictionary<long, string>> FindItemNames(IReadOnlyCollection<long> itemIds) =>
        (await Query<(long Id, string Name)>("SELECT id, name FROM tools_dofus.item WHERE id = ANY(@ItemIds)", new { ItemIds = itemIds.ToArray() }))
            .ToDictionary(row => row.Id, row => row.Name);

    // Les sous-ingrédients d'un ingrédient supprimé partent avec lui (ON DELETE CASCADE).
    public Task DeleteWorkshopIngredients(IReadOnlyCollection<long> ingredientIds) =>
        Execute("DELETE FROM tools_dofus.workshop_item_ingredient WHERE id = ANY(@Ids)", new { Ids = ingredientIds.ToArray() });

    public Task InsertWorkshopIngredients(IReadOnlyList<NewWorkshopIngredient> ingredients) =>
        Execute("""
            INSERT INTO tools_dofus.workshop_item_ingredient (workshop_item_id, item_id, parent_ingredient_id, quantity_obtained)
            SELECT workshop_item_id, item_id, parent_ingredient_id, 0
            FROM unnest(@WorkshopItemIds, @ItemIds, @ParentIds) WITH ORDINALITY AS w(workshop_item_id, item_id, parent_ingredient_id, position)
            ORDER BY position
            """,
            new
            {
                WorkshopItemIds = ingredients.Select(ingredient => ingredient.WorkshopItemId).ToArray(),
                ItemIds = ingredients.Select(ingredient => ingredient.ItemId).ToArray(),
                ParentIds = ingredients.Select(ingredient => ingredient.ParentIngredientId).ToArray(),
            });

    // Supprime les images des propriétaires donnés, puis écrit X1 et X2 de chacun quand le fichier existe.
    private async Task ReplaceImages(string table, string ownerColumn, IReadOnlyList<ImageLink> images)
    {
        await Execute($"DELETE FROM tools_dofus.{table} WHERE {ownerColumn} = ANY(@OwnerIds)", new { OwnerIds = images.Select(image => image.OwnerId).ToArray() });
        var rows = images.SelectMany(image => new[] { (image, Resolution: "X1", Exists: image.X1), (image, Resolution: "X2", Exists: image.X2) })
            .Where(row => row.Exists).ToList();
        await Execute($"""
            INSERT INTO tools_dofus.{table} ({ownerColumn}, icon_id, resolution)
            SELECT owner_id, icon_id, resolution
            FROM unnest(@OwnerIds, @IconIds, @Resolutions) WITH ORDINALITY AS i(owner_id, icon_id, resolution, position)
            ORDER BY position
            """,
            new
            {
                OwnerIds = rows.Select(row => row.image.OwnerId).ToArray(),
                IconIds = rows.Select(row => row.image.IconId).ToArray(),
                Resolutions = rows.Select(row => row.Resolution).ToArray(),
            });
    }

    private Task<IEnumerable<T>> Query<T>(string sql, object? parameters) =>
        Connection().QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction));

    private Task Execute(string sql, object parameters) =>
        Connection().ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : la synchronisation doit être encadrée.");
}
