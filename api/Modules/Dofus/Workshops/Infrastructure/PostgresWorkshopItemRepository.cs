using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresWorkshopItemRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IWorkshopItemRepository
{
    public async Task<WorkshopItemContent?> FindItem(long workshopId, long workshopItemId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var item = await connection.QuerySingleOrDefaultAsync<ItemRow>(new CommandDefinition(
            """
            SELECT id, item_id AS ItemId, quantity::bigint AS Quantity
            FROM tools_dofus.workshop_item
            WHERE id = @WorkshopItemId AND workshop_id = @WorkshopId
            """,
            new { WorkshopItemId = workshopItemId, WorkshopId = workshopId }));
        if (item is null) return null;

        var ingredients = (await connection.QueryAsync<WorkshopIngredientNode>(new CommandDefinition(
            """
            SELECT id, item_id AS ItemId, parent_ingredient_id AS ParentIngredientId, quantity_obtained::bigint AS QuantityObtained
            FROM tools_dofus.workshop_item_ingredient
            WHERE workshop_item_id = @WorkshopItemId
            """,
            new { WorkshopItemId = workshopItemId }))).ToDictionary(node => node.Id);

        var itemIds = ingredients.Values.Select(node => node.ItemId).Append(item.ItemId).Distinct().ToArray();
        var recipeQuantities = (await connection.QueryAsync<RecipeRow>(new CommandDefinition(
            """
            SELECT item_id AS ItemId, ingredient_id AS IngredientId, quantity::bigint AS Quantity
            FROM tools_dofus.recipe
            WHERE item_id = ANY(@ItemIds)
            """,
            new { ItemIds = itemIds }))).ToDictionary(row => (row.ItemId, row.IngredientId), row => row.Quantity);

        return new WorkshopItemContent(item.Id, item.ItemId, item.Quantity, ingredients, recipeQuantities);
    }

    public async Task<long?> FindWorkshopItemIdOfIngredient(long workshopId, long ingredientId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            """
            SELECT wi.id
            FROM tools_dofus.workshop_item_ingredient wii
            JOIN tools_dofus.workshop_item wi ON wi.id = wii.workshop_item_id
            WHERE wii.id = @IngredientId AND wi.workshop_id = @WorkshopId
            """,
            new { IngredientId = ingredientId, WorkshopId = workshopId }));
    }

    public async Task<HashSet<long>> FindItemIds(long workshopId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<long>(new CommandDefinition(
            "SELECT item_id FROM tools_dofus.workshop_item WHERE workshop_id = @WorkshopId",
            new { WorkshopId = workshopId }))).ToHashSet();
    }

    public async Task<HashSet<long>> FindExistingItemIds(int gameVersionId, IReadOnlyCollection<long> itemIds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<long>(new CommandDefinition(
            "SELECT id FROM tools_dofus.item WHERE game_version_id = @GameVersionId AND id = ANY(@ItemIds)",
            new { GameVersionId = gameVersionId, ItemIds = itemIds.ToArray() }))).ToHashSet();
    }

    public async Task<long> AddItem(long workshopId, long itemId, long quantity)
    {
        var workshopItemId = await Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop_item (workshop_id, item_id, quantity)
            VALUES (@WorkshopId, @ItemId, @Quantity)
            RETURNING id
            """,
            new { WorkshopId = workshopId, ItemId = itemId, Quantity = (int)quantity },
            session.Transaction));

        await InsertRecipeIngredients(workshopItemId, null, itemId);
        return workshopItemId;
    }

    public Task AddSubIngredients(long workshopItemId, long parentIngredientId, long craftedItemId) =>
        InsertRecipeIngredients(workshopItemId, parentIngredientId, craftedItemId);

    public Task DeleteItem(long workshopId, long workshopItemId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop_item WHERE id = @WorkshopItemId AND workshop_id = @WorkshopId",
            new { WorkshopItemId = workshopItemId, WorkshopId = workshopId },
            session.Transaction));

    public Task UpdateItemQuantity(long workshopItemId, long quantity) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "UPDATE tools_dofus.workshop_item SET quantity = @Quantity WHERE id = @WorkshopItemId",
            new { Quantity = (int)quantity, WorkshopItemId = workshopItemId },
            session.Transaction));

    public async Task UpdateObtained(IReadOnlyDictionary<long, long> quantityObtainedByIngredientId)
    {
        foreach (var (ingredientId, quantityObtained) in quantityObtainedByIngredientId)
        {
            await Connection().ExecuteAsync(new CommandDefinition(
                "UPDATE tools_dofus.workshop_item_ingredient SET quantity_obtained = @QuantityObtained WHERE id = @IngredientId",
                new { QuantityObtained = (int)quantityObtained, IngredientId = ingredientId },
                session.Transaction));
        }
    }

    public Task DeleteSubIngredients(long parentIngredientId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop_item_ingredient WHERE parent_ingredient_id = @ParentIngredientId",
            new { ParentIngredientId = parentIngredientId },
            session.Transaction));

    // Ingrédients insérés dans l'ordre de la recette, comme l'API Java.
    private Task InsertRecipeIngredients(long workshopItemId, long? parentIngredientId, long itemId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop_item_ingredient (workshop_item_id, item_id, parent_ingredient_id, quantity_obtained)
            SELECT @WorkshopItemId, r.ingredient_id, @ParentIngredientId, 0
            FROM tools_dofus.recipe r
            WHERE r.item_id = @ItemId
            ORDER BY r.ctid
            """,
            new { WorkshopItemId = workshopItemId, ParentIngredientId = parentIngredientId, ItemId = itemId },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record ItemRow(long Id, long ItemId, long Quantity);
    private sealed record RecipeRow(long ItemId, long IngredientId, long Quantity);
}
