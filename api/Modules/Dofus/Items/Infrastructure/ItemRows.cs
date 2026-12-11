using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Infrastructure;

// Lecture d'un objet complet (type et présence d'une recette), partagée par les lecteurs du module.
public static class ItemRows
{
    public const string Select = """
        SELECT i.id, i.asset_id AS AssetId, i.game_version_id AS GameVersionId, i.name, i.level, i.description,
               it.id AS ItemTypeId, it.asset_id AS ItemTypeAssetId, it.name AS ItemTypeName,
               it.game_version_id AS ItemTypeGameVersionId,
               EXISTS (SELECT 1 FROM tools_dofus.recipe r WHERE r.item_id = i.id) AS HasRecipe
        FROM tools_dofus.item i
        JOIN tools_dofus.item_type it ON i.item_type_id = it.id AND i.game_version_id = it.game_version_id
        """;

    public sealed record Row(
        long Id, int AssetId, int GameVersionId, string Name, int Level, string? Description,
        int ItemTypeId, int ItemTypeAssetId, string ItemTypeName, int ItemTypeGameVersionId, bool HasRecipe);

    public static ItemView ToView(Row row, List<ItemImageView> images, long? quantity, List<FarmZoneView> farmZones) => new(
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
}
