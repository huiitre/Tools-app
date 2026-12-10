using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Saisie de la quantité obtenue d'une ressource ; sans effet sur un ingrédient crafté.
public sealed class UpdateIngredientQuantityObtainedUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopItemRepository workshopItemRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long workshopId, long ingredientId, long quantityObtained)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        var workshopItemId = await workshopItemRepository.FindWorkshopItemIdOfIngredient(workshopId, ingredientId)
            ?? throw WorkshopErrors.IngredientNotFound();
        var item = await workshopItemRepository.FindItem(workshopId, workshopItemId) ?? throw WorkshopErrors.IngredientNotFound();

        var ingredient = item.IngredientsById[ingredientId];
        var quantities = item.Quantities();
        if (quantities.IsCrafted(ingredient)) return;

        var capped = quantities.CappedObtained(ingredient, quantityObtained);

        await using var transaction = await transactionManager.BeginAsync();
        await workshopItemRepository.UpdateObtained(new Dictionary<long, long> { [ingredientId] = capped });
        await transaction.CommitAsync();
    }
}
