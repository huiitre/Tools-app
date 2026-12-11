using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Infrastructure;

// Images et zones de farm d'une liste d'objets, en un nombre fixe de requêtes, sur la connexion de l'appelant.
public sealed class ItemDetailsLoader(DofusAssetUrlBuilder assetUrlBuilder)
{
    public async Task<ILookup<long, ItemImageView>> LoadImages(NpgsqlConnection connection, IReadOnlyCollection<long> itemIds, string gameVersionCode)
    {
        var images = await connection.QueryAsync<ImageRow>(new CommandDefinition(
            """
            SELECT id AS Id, item_id AS OwnerId, icon_id::bigint AS IconId, resolution AS Resolution
            FROM tools_dofus.item_image
            WHERE item_id = ANY(@ItemIds)
            ORDER BY id
            """,
            new { ItemIds = itemIds.ToArray() }));

        return images.ToLookup(
            image => image.OwnerId,
            image => new ItemImageView(image.Id, image.OwnerId, image.Resolution, image.IconId,
                assetUrlBuilder.Image("item", image.IconId, image.Resolution, gameVersionCode)));
    }

    // Une zone de farm = une sous-zone où vit au moins un monstre qui lâche l'objet ; les expéditions sont exclues.
    public async Task<Dictionary<long, List<FarmZoneView>>> LoadFarmZones(NpgsqlConnection connection, IReadOnlyCollection<long> itemIds, string gameVersionCode)
    {
        if (itemIds.Count == 0) return [];

        var rows = (await connection.QueryAsync<FarmRow>(new CommandDefinition(
            """
            SELECT DISTINCT
                md.item_id AS ItemId,
                a.id AS AreaId, a.asset_id AS AreaAssetId, a.name AS AreaName,
                s.id AS SubareaId, s.asset_id AS SubareaAssetId, s.name AS SubareaName,
                m.id AS MonsterId, m.name AS MonsterName, m.is_boss AS MonsterIsBoss
            FROM tools_dofus.monster_drop md
            JOIN tools_dofus.monster m ON md.monster_id = m.id
            JOIN tools_dofus.monster_subarea ms ON m.id = ms.monster_id
            JOIN tools_dofus.subarea s ON ms.subarea_id = s.id
            JOIN tools_dofus.area a ON s.area_id = a.id
            WHERE md.item_id = ANY(@ItemIds)
              AND a.name NOT IN ('Expéditions')
            ORDER BY md.item_id, a.name, s.name, m.name
            """,
            new { ItemIds = itemIds.ToArray() }))).ToList();

        if (rows.Count == 0) return [];

        var monsterImages = (await connection.QueryAsync<ImageRow>(new CommandDefinition(
            """
            SELECT id AS Id, monster_id AS OwnerId, icon_id AS IconId, resolution AS Resolution
            FROM tools_dofus.monster_image
            WHERE monster_id = ANY(@MonsterIds)
            ORDER BY id
            """,
            new { MonsterIds = rows.Select(row => row.MonsterId).Distinct().ToArray() }))).ToLookup(
            image => image.OwnerId,
            image => new MonsterImageView(image.Id, image.OwnerId, image.Resolution, image.IconId,
                assetUrlBuilder.Image("monster", image.IconId, image.Resolution, gameVersionCode)));

        return rows
            .GroupBy(row => row.ItemId)
            .ToDictionary(item => item.Key, item =>
            {
                // Zone principale : celle qui a le plus de monstres ; à égalité, l'ordre qu'avait l'API Java.
                var zoneOrder = JavaHashMapOrder.Of(item.Select(ZoneKey).ToList());
                var zones = item
                    .GroupBy(ZoneKey)
                    .OrderByDescending(zone => zone.Count())
                    .ThenBy(zone => zoneOrder.IndexOf(zone.Key))
                    .ToList();

                return zones.Select((zone, index) =>
                {
                    var first = zone.First();
                    return new FarmZoneView(
                        new AreaView(first.AreaId, first.AreaAssetId, first.AreaName),
                        new SubareaView(first.SubareaId, first.AreaId, first.SubareaAssetId, first.SubareaName),
                        zone.Select(row => new MonsterView(row.MonsterId, row.MonsterName, monsterImages[row.MonsterId].ToList(), row.MonsterIsBoss)).ToList(),
                        index == 0);
                }).ToList();
            });
    }

    private static string ZoneKey(FarmRow row) => $"{row.AreaId}-{row.SubareaId}";

    private sealed record ImageRow(long Id, long OwnerId, long IconId, string Resolution);

    private sealed record FarmRow(
        long ItemId,
        long AreaId, long AreaAssetId, string AreaName,
        long SubareaId, long SubareaAssetId, string SubareaName,
        long MonsterId, string MonsterName, bool MonsterIsBoss);
}
