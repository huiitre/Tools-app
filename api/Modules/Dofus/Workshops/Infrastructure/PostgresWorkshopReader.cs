using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Breeds.Application.Views;
using Tools.Api.Modules.Dofus.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Items.Infrastructure;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;
using Tools.Api.Modules.Dofus.Jobs.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Infrastructure;

// Ateliers assemblés en quelques requêtes groupées, quel que soit leur nombre.
public sealed class PostgresWorkshopReader(
    NpgsqlDataSource dataSource,
    ItemDetailsLoader itemDetailsLoader,
    DofusAssetUrlBuilder assetUrlBuilder) : IWorkshopReader
{
    private const string WorkshopColumns = """
        w.id, w.name, COALESCE(w.is_active, false) AS Active, w.is_pinned AS Pinned,
        w.user_id AS OwnerUserId, w.game_version_id::int AS GameVersionId, gv.code AS GameVersionCode
        FROM tools_dofus.workshop w
        JOIN tools_dofus.game_version gv ON gv.id = w.game_version_id
        """;

    private const string ItemSelect = """
        SELECT i.id, i.asset_id AS AssetId, i.game_version_id AS GameVersionId, i.name, i.level, i.description,
               it.id AS ItemTypeId, it.asset_id AS ItemTypeAssetId, it.name AS ItemTypeName,
               it.game_version_id AS ItemTypeGameVersionId,
               EXISTS (SELECT 1 FROM tools_dofus.recipe r WHERE r.item_id = i.id) AS HasRecipe
        FROM tools_dofus.item i
        JOIN tools_dofus.item_type it ON i.item_type_id = it.id AND i.game_version_id = it.game_version_id
        """;

    public async Task<List<WorkshopView>> ListOwned(long userId, int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var workshops = (await connection.QueryAsync<WorkshopRow>(new CommandDefinition(
            $"SELECT {WorkshopColumns} WHERE w.user_id = @UserId AND w.game_version_id = @GameVersionId ORDER BY w.is_pinned DESC, w.name ASC",
            new { UserId = userId, GameVersionId = gameVersionId }))).ToList();

        return await ToViews(connection, workshops, withFarmZones: false);
    }

    public async Task<WorkshopView> GetOwned(long userId, long workshopId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var workshop = await connection.QuerySingleAsync<WorkshopRow>(new CommandDefinition(
            $"SELECT {WorkshopColumns} WHERE w.id = @WorkshopId AND w.user_id = @UserId",
            new { WorkshopId = workshopId, UserId = userId }));

        return (await ToViews(connection, [workshop], withFarmZones: false))[0];
    }

    public async Task<WorkshopDetailView?> GetDetail(long viewerUserId, long workshopId, int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var workshop = await connection.QuerySingleOrDefaultAsync<WorkshopRow>(new CommandDefinition(
            $"SELECT {WorkshopColumns} WHERE w.id = @WorkshopId AND w.game_version_id = @GameVersionId",
            new { WorkshopId = workshopId, GameVersionId = gameVersionId }));
        if (workshop is null) return null;

        var view = (await ToViews(connection, [workshop], withFarmZones: true))[0];
        return new WorkshopDetailView(view.Name, view.Breeds, view.Jobs, view.Items, view.Links, workshop.OwnerUserId == viewerUserId);
    }

    public async Task<List<WorkshopItemView>> GetItems(long workshopId, IReadOnlyCollection<long> workshopItemIds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var workshop = await connection.QuerySingleAsync<WorkshopRow>(new CommandDefinition(
            $"SELECT {WorkshopColumns} WHERE w.id = @WorkshopId",
            new { WorkshopId = workshopId }));

        var items = await LoadItems(connection, [workshopId], workshopItemIds.ToArray(), workshop.GameVersionId, workshop.GameVersionCode, withFarmZones: true);
        return items[workshopId].ToList();
    }

    public async Task<List<ItemView>> SearchCraftableItems(int gameVersionId, string gameVersionCode, long workshopId, string? query)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = (await connection.QueryAsync<ItemRow>(new CommandDefinition(
            $"""
            {ItemSelect}
            WHERE i.game_version_id = @GameVersionId
              AND EXISTS (SELECT 1 FROM tools_dofus.recipe r WHERE r.item_id = i.id)
              AND NOT EXISTS (SELECT 1 FROM tools_dofus.workshop_item wi WHERE wi.item_id = i.id AND wi.workshop_id = @WorkshopId)
              AND i.name ILIKE @Like
            ORDER BY i.name
            LIMIT 100
            """,
            new { GameVersionId = gameVersionId, WorkshopId = workshopId, Like = $"%{(string.IsNullOrWhiteSpace(query) ? "" : query)}%" }))).ToList();

        var itemIds = rows.Select(row => row.Id).ToList();
        var images = await itemDetailsLoader.LoadImages(connection, itemIds, gameVersionCode);
        var farmZones = await itemDetailsLoader.LoadFarmZones(connection, itemIds, gameVersionCode);

        return rows.Select(row => ToItemView(row, images[row.Id].ToList(), null, farmZones.GetValueOrDefault(row.Id) ?? [])).ToList();
    }

    private async Task<List<WorkshopView>> ToViews(NpgsqlConnection connection, List<WorkshopRow> workshops, bool withFarmZones)
    {
        if (workshops.Count == 0) return [];

        // Tous les ateliers lus ensemble appartiennent au même utilisateur et à la même version.
        var ownerUserId = workshops[0].OwnerUserId;
        var gameVersionId = workshops[0].GameVersionId;
        var gameVersionCode = workshops[0].GameVersionCode;
        var workshopIds = workshops.Select(workshop => workshop.Id).ToArray();
        var parameters = new { WorkshopIds = workshopIds, UserId = ownerUserId };

        // Ordre de la table des tags, celui de la liste des tags : l'API Java ne triait pas.
        var tags = (await connection.QueryAsync<TagRow>(new CommandDefinition(
            """
            SELECT wht.workshop_id AS WorkshopId, wt.id, wt.name, wt.color
            FROM tools_dofus.workshop_tag wt
            JOIN tools_dofus.workshop_has_tag wht ON wht.tag_id = wt.id
            WHERE wht.workshop_id = ANY(@WorkshopIds) AND wt.user_id = @UserId
            ORDER BY wt.ctid
            """, parameters))).ToLookup(row => row.WorkshopId, row => new WorkshopTagView(row.Id, row.Name, row.Color));

        var links = (await connection.QueryAsync<LinkRow>(new CommandDefinition(
            """
            SELECT wl.workshop_id AS WorkshopId, wl.id, wl.source, wl.url, wl.label
            FROM tools_dofus.workshop_link wl
            WHERE wl.workshop_id = ANY(@WorkshopIds)
            ORDER BY wl.created_at ASC
            """, parameters))).ToLookup(row => row.WorkshopId, row => new WorkshopLinkView(row.Id, row.Source, row.Url, row.Label));

        var breeds = (await connection.QueryAsync<IconRow>(new CommandDefinition(
            """
            SELECT whb.workshop_id AS WorkshopId, b.id, b.name, bi.icon_id::bigint AS IconId
            FROM tools_dofus.workshop_has_breed whb
            JOIN tools_dofus.breed b ON b.id = whb.breed_id
            LEFT JOIN tools_dofus.breed_image bi ON bi.breed_id = whb.breed_id AND bi.sex = whb.sex
            WHERE whb.workshop_id = ANY(@WorkshopIds)
            ORDER BY b.name
            """, parameters))).ToLookup(row => row.WorkshopId, row => new BreedView(
                row.Id, row.Name, row.IconId is null ? null : assetUrlBuilder.Icon("class_head", $"Head_{row.IconId}")));

        var jobs = (await connection.QueryAsync<IconRow>(new CommandDefinition(
            """
            SELECT whj.workshop_id AS WorkshopId, j.id, j.name, j.icon_id::bigint AS IconId
            FROM tools_dofus.workshop_has_job whj
            JOIN tools_dofus.job j ON j.id = whj.job_id
            WHERE whj.workshop_id = ANY(@WorkshopIds)
            ORDER BY j.name
            """, parameters))).ToLookup(row => row.WorkshopId, row => new JobView(
                row.Id, row.Name, row.IconId is null ? null : assetUrlBuilder.Icon("job", row.IconId.Value.ToString())));

        var items = await LoadItems(connection, workshopIds, null, gameVersionId, gameVersionCode, withFarmZones);

        return workshops.Select(workshop => new WorkshopView(
            workshop.Id,
            workshop.Name,
            workshop.Active,
            tags[workshop.Id].ToList(),
            links[workshop.Id].ToList(),
            workshop.Pinned,
            breeds[workshop.Id].ToList(),
            jobs[workshop.Id].ToList(),
            items[workshop.Id].ToList())).ToList();
    }

    // workshopItemIds null = tous les objets des ateliers.
    private async Task<ILookup<long, WorkshopItemView>> LoadItems(
        NpgsqlConnection connection, long[] workshopIds, long[]? workshopItemIds, int gameVersionId, string gameVersionCode, bool withFarmZones)
    {
        var workshopItems = (await connection.QueryAsync<WorkshopItemRow>(new CommandDefinition(
            """
            SELECT id, workshop_id AS WorkshopId, item_id AS ItemId, quantity::bigint AS Quantity
            FROM tools_dofus.workshop_item
            WHERE workshop_id = ANY(@WorkshopIds) AND (CAST(@WorkshopItemIds AS bigint[]) IS NULL OR id = ANY(@WorkshopItemIds))
            """, new { WorkshopIds = workshopIds, WorkshopItemIds = workshopItemIds }))).ToList();
        if (workshopItems.Count == 0) return Array.Empty<WorkshopItemView>().ToLookup(item => item.WorkshopId);

        var ingredients = (await connection.QueryAsync<IngredientRow>(new CommandDefinition(
            """
            SELECT id, workshop_item_id AS WorkshopItemId, item_id AS ItemId,
                   parent_ingredient_id AS ParentIngredientId, quantity_obtained::bigint AS QuantityObtained
            FROM tools_dofus.workshop_item_ingredient
            WHERE workshop_item_id = ANY(@WorkshopItemIds)
            """, new { WorkshopItemIds = workshopItems.Select(item => item.Id).ToArray() }))).ToList();

        var itemIds = workshopItems.Select(item => item.ItemId).Concat(ingredients.Select(ingredient => ingredient.ItemId)).Distinct().ToList();

        var recipeQuantities = (await connection.QueryAsync<RecipeRow>(new CommandDefinition(
            """
            SELECT item_id AS ItemId, ingredient_id AS IngredientId, quantity::bigint AS Quantity
            FROM tools_dofus.recipe
            WHERE item_id = ANY(@ItemIds)
            """, new { ItemIds = itemIds.ToArray() })))
            .ToDictionary(row => (row.ItemId, row.IngredientId), row => row.Quantity);

        var itemsById = (await connection.QueryAsync<ItemRow>(new CommandDefinition(
            $"{ItemSelect} WHERE i.game_version_id = @GameVersionId AND i.id = ANY(@ItemIds)", new { GameVersionId = gameVersionId, ItemIds = itemIds.ToArray() }))).ToDictionary(row => row.Id);

        var images = await itemDetailsLoader.LoadImages(connection, itemIds, gameVersionCode);
        var farmZones = withFarmZones ? await itemDetailsLoader.LoadFarmZones(connection, itemIds, gameVersionCode) : [];

        ItemView Item(long itemId, long quantity) => ToItemView(itemsById[itemId], images[itemId].ToList(), quantity, farmZones.GetValueOrDefault(itemId) ?? []);

        var ingredientsByWorkshopItem = ingredients.ToLookup(ingredient => ingredient.WorkshopItemId);

        return workshopItems.Select(workshopItem =>
        {
            var itemIngredients = ingredientsByWorkshopItem[workshopItem.Id].ToList();
            var quantities = new WorkshopQuantities(
                workshopItem.ItemId,
                workshopItem.Quantity,
                itemIngredients.ToDictionary(row => row.Id, row => new WorkshopIngredientNode(row.Id, row.ItemId, row.ParentIngredientId, row.QuantityObtained)),
                recipeQuantities);

            var ingredientViews = itemIngredients.Select(row =>
            {
                var node = new WorkshopIngredientNode(row.Id, row.ItemId, row.ParentIngredientId, row.QuantityObtained);
                return new WorkshopIngredientView(
                    row.Id,
                    workshopItem.Id,
                    Item(row.ItemId, quantities.PerCraft(node)),
                    row.ParentIngredientId,
                    row.QuantityObtained,
                    quantities.Required(node));
            }).ToList();

            return new WorkshopItemView(
                workshopItem.Id,
                workshopItem.WorkshopId,
                Item(workshopItem.ItemId, workshopItem.Quantity),
                workshopItem.Quantity,
                ingredientViews);
        }).ToLookup(item => item.WorkshopId);
    }

    private static ItemView ToItemView(ItemRow row, List<ItemImageView> images, long? quantity, List<FarmZoneView> farmZones) => new(
        row.Id,
        row.Name,
        row.Description,
        row.HasRecipe,
        row.AssetId,
        row.GameVersionId,
        row.Level,
        new ItemTypeView(row.ItemTypeId, row.ItemTypeAssetId, row.ItemTypeGameVersionId, row.ItemTypeName),
        images,
        null,
        quantity,
        farmZones);

    private sealed record WorkshopRow(long Id, string Name, bool Active, bool Pinned, long OwnerUserId, int GameVersionId, string GameVersionCode);
    private sealed record TagRow(long WorkshopId, long Id, string Name, string Color);
    private sealed record LinkRow(long WorkshopId, long Id, string Source, string Url, string Label);
    private sealed record IconRow(long WorkshopId, long Id, string Name, long? IconId);
    private sealed record WorkshopItemRow(long Id, long WorkshopId, long ItemId, long Quantity);
    private sealed record IngredientRow(long Id, long WorkshopItemId, long ItemId, long? ParentIngredientId, long QuantityObtained);
    private sealed record RecipeRow(long ItemId, long IngredientId, long Quantity);
    private sealed record ItemRow(
        long Id, int AssetId, int GameVersionId, string Name, int Level, string? Description,
        int ItemTypeId, int ItemTypeAssetId, string ItemTypeName, int ItemTypeGameVersionId, bool HasRecipe);
}
