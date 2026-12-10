using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Tools.Api.Modules.Dofus.Catalogue.Application.Views;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Items.Infrastructure;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Infrastructure;

// Référentiel en lecture seule : chaque requête ouvre sa propre connexion.
public sealed class PostgresCatalogueRepository(
    NpgsqlDataSource dataSource,
    ItemDetailsLoader itemDetailsLoader) : ICatalogueRepository
{
    private static readonly Dictionary<string, string> SortColumns = new()
    {
        ["name"] = "i.name",
        ["level"] = "i.level",
        ["type"] = "it.name",
        ["asset_id"] = "i.asset_id",
        ["id"] = "i.id",
    };

    // Recherche : nom contenant q (sans tenir compte de la casse), ou id / asset_id égal à q.
    private const string SearchFrom = """
        FROM tools_dofus.item i
        LEFT JOIN tools_dofus.item_type it ON it.id = i.item_type_id
        WHERE i.game_version_id = @GameVersionId
          AND (CAST(@QLike AS TEXT) IS NULL
               OR i.name ILIKE @QLike
               OR CAST(i.id AS TEXT) = @QExact
               OR CAST(i.asset_id AS TEXT) = @QExact)
        """;

    private const string ItemColumns = """
        i.id AS Id, i.asset_id AS AssetId, i.game_version_id AS GameVersionId, i.name AS Name,
        i.description AS Description, i.level AS Level,
        it.id AS ItemTypeId, it.name AS ItemTypeName, it.asset_id AS ItemTypeAssetId,
        EXISTS (SELECT 1 FROM tools_dofus.recipe rec WHERE rec.item_id = i.id) AS HasRecipe
        """;

    public async Task<List<ItemView>> Search(CatalogueSearchQuery query, int gameVersionId, string gameVersionCode)
    {
        var orderBy = query.Sort is not null && SortColumns.TryGetValue(query.Sort, out var column)
            ? $"{column} {(query.Descending ? "DESC" : "ASC")}, i.id ASC"
            : "i.id ASC";

        await using var connection = await dataSource.OpenConnectionAsync();

        var rows = (await connection.QueryAsync<ItemRow>(new CommandDefinition(
            $"SELECT {ItemColumns}, NULL::bigint AS ParentItemId, NULL::integer AS Quantity {SearchFrom} ORDER BY {orderBy} LIMIT @Limit OFFSET @Offset",
            new
            {
                GameVersionId = gameVersionId,
                QLike = query.Q is null ? null : $"%{query.Q}%",
                QExact = query.Q,
                Limit = query.PageSize,
                Offset = (query.Page - 1) * query.PageSize,
            }))).ToList();

        return await ToViews(connection, rows, gameVersionCode);
    }

    public async Task<long> Count(string? q, int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            $"SELECT COUNT(*) {SearchFrom}",
            new { GameVersionId = gameVersionId, QLike = q is null ? null : $"%{q}%", QExact = q }));
    }

    public async Task<List<ItemView>> FindRecipeIngredients(long itemId, string gameVersionCode)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var rows = (await connection.QueryAsync<ItemRow>(new CommandDefinition(
            $"""
            SELECT {ItemColumns}, r.item_id AS ParentItemId, r.quantity AS Quantity
            FROM tools_dofus.item i
            LEFT JOIN tools_dofus.item_type it ON it.id = i.item_type_id
            JOIN tools_dofus.recipe r ON r.ingredient_id = i.id
            WHERE r.item_id = @ItemId
            ORDER BY r.id
            """,
            new { ItemId = itemId }))).ToList();

        return await ToViews(connection, rows, gameVersionCode);
    }

    private async Task<List<ItemView>> ToViews(NpgsqlConnection connection, List<ItemRow> rows, string gameVersionCode)
    {
        if (rows.Count == 0) return [];

        var itemIds = rows.Select(row => row.Id).ToList();
        var farmZones = await itemDetailsLoader.LoadFarmZones(connection, itemIds, gameVersionCode);
        var images = await itemDetailsLoader.LoadImages(connection, itemIds, gameVersionCode);

        // Le type porte la version de l'objet, comme dans l'API Java.
        return rows.Select(row => new ItemView(
            row.Id,
            row.Name,
            row.Description,
            row.HasRecipe,
            row.AssetId,
            row.GameVersionId,
            row.Level,
            new ItemTypeView(row.ItemTypeId, row.ItemTypeAssetId, row.GameVersionId, row.ItemTypeName),
            images[row.Id].ToList(),
            row.ParentItemId,
            row.Quantity,
            farmZones.GetValueOrDefault(row.Id))).ToList();
    }

    private sealed record ItemRow(
        long Id, int AssetId, int GameVersionId, string Name, string? Description, int Level,
        int ItemTypeId, string ItemTypeName, int ItemTypeAssetId, bool HasRecipe,
        long? ParentItemId, int? Quantity);
}
