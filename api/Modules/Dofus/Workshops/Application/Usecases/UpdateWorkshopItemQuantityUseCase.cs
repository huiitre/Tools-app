using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Change le nombre d'exemplaires à fabriquer et réajuste les quantités obtenues.
public sealed class UpdateWorkshopItemQuantityUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopItemRepository workshopItemRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long workshopId, long workshopItemId, long quantity)
    {
        WorkshopQuantities.ValidateItemQuantity(quantity);
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        var item = await workshopItemRepository.FindItem(workshopId, workshopItemId) ?? throw WorkshopErrors.WorkshopItemNotFound();

        await using var transaction = await transactionManager.BeginAsync();
        await workshopItemRepository.UpdateItemQuantity(workshopItemId, quantity);
        if (quantity != item.Quantity)
            await workshopItemRepository.UpdateObtained(item.Quantities().ObtainedAfterQuantityChange(quantity));
        await transaction.CommitAsync();
    }
}
