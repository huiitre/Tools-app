using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Application.Usecases;

public sealed class GetItemsMetadataUseCase(
    UseCaseAuthorizer authorizer,
    IItemRepository itemRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<List<ItemLightView>> Execute(int gameVersionId, IReadOnlyCollection<long> assetIds)
    {
        if (assetIds.Count == 0) return [];

        return await itemRepository.FindLightByAssetIds(gameVersionId, assetIds);
    }
}
