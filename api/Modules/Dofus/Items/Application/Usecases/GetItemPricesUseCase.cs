using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Application.Usecases;

// Prix de l'utilisateur, de la communauté et le dernier connu, directs et de craft, sur le serveur choisi.
public sealed class GetItemPricesUseCase(
    UseCaseAuthorizer authorizer,
    IItemPriceRepository itemPriceRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<List<ItemPriceView>> Execute(int gameServerId, IReadOnlyCollection<long> itemIds)
    {
        if (itemIds.Count == 0) return [];
        return await itemPriceRepository.FindPrices(itemIds, CurrentUser.UserId, gameServerId);
    }
}
