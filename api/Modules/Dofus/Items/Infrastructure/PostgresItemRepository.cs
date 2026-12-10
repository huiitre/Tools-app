using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Infrastructure;

// Référentiel en lecture seule : chaque requête ouvre sa propre connexion.
public sealed class PostgresItemRepository(
    NpgsqlDataSource dataSource,
    DofusAssetUrlBuilder assetUrlBuilder) : IItemRepository
{
    // Deux requêtes quel que soit le nombre d'objets : les objets, puis toutes leurs images.
    public async Task<List<ItemLightView>> FindLightByAssetIds(int gameVersionId, IReadOnlyCollection<long> assetIds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var items = (await connection.QueryAsync<ItemLightRow>(new CommandDefinition(
            """
            SELECT i.id AS Id, i.asset_id AS AssetId, i.game_version_id AS GameVersionId, i.name AS Name,
                   i.level AS Level, gv.code AS GameVersionCode,
                   it.id AS ItemTypeId, it.asset_id AS ItemTypeAssetId, it.name AS ItemTypeName,
                   it.game_version_id AS ItemTypeGameVersionId
            FROM tools_dofus.item i
            JOIN tools_dofus.item_type it ON i.item_type_id = it.id AND i.game_version_id = it.game_version_id
            JOIN tools_dofus.game_version gv ON gv.id = i.game_version_id
            WHERE i.game_version_id = @GameVersionId AND i.asset_id = ANY(@AssetIds)
            """,
            new { GameVersionId = gameVersionId, AssetIds = assetIds.Select(id => (int)id).ToArray() }))).ToList();

        if (items.Count == 0) return [];

        var images = (await connection.QueryAsync<ItemImageRow>(new CommandDefinition(
            """
            SELECT id AS Id, item_id AS ItemId, icon_id AS IconId, resolution AS Resolution
            FROM tools_dofus.item_image
            WHERE item_id = ANY(@ItemIds)
            ORDER BY id
            """,
            new { ItemIds = items.Select(item => item.Id).ToArray() }))).ToLookup(image => image.ItemId);

        return items.Select(item => new ItemLightView(
            item.Id,
            item.Name,
            item.Level,
            item.GameVersionId,
            item.AssetId,
            new ItemTypeView(item.ItemTypeId, item.ItemTypeAssetId, item.ItemTypeGameVersionId, item.ItemTypeName),
            images[item.Id]
                .Select(image => new ItemImageView(
                    image.Id, image.ItemId, image.Resolution, image.IconId,
                    assetUrlBuilder.Image("item", image.IconId, image.Resolution, item.GameVersionCode)))
                .ToList())).ToList();
    }

    private sealed record ItemLightRow(
        long Id, int AssetId, int GameVersionId, string Name, int Level, string GameVersionCode,
        int ItemTypeId, int ItemTypeAssetId, string ItemTypeName, int ItemTypeGameVersionId);

    private sealed record ItemImageRow(long Id, long ItemId, int IconId, string Resolution);
}
