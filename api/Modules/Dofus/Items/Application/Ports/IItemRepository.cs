using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Application.Ports;

public interface IItemRepository
{
    // Les objets trouvés seulement : un asset_id inconnu est ignoré.
    Task<List<ItemLightView>> FindLightByAssetIds(int gameVersionId, IReadOnlyCollection<long> assetIds);
}
