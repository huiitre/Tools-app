using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Ne plus crafter un ingrédient : ses sous-ingrédients partent et il repasse à 0 obtenu.
public sealed class UncraftIngredientUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopItemRepository workshopItemRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long workshopId, long ingredientId)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        var workshopItemId = await workshopItemRepository.FindWorkshopItemIdOfIngredient(workshopId, ingredientId)
            ?? throw WorkshopErrors.IngredientNotFound();
        var item = await workshopItemRepository.FindItem(workshopId, workshopItemId) ?? throw WorkshopErrors.IngredientNotFound();
        if (!item.Quantities().IsCrafted(item.IngredientsById[ingredientId])) throw WorkshopErrors.IngredientNotCrafted();

        await using var transaction = await transactionManager.BeginAsync();
        await workshopItemRepository.DeleteSubIngredients(ingredientId);
        await workshopItemRepository.UpdateObtained(new Dictionary<long, long> { [ingredientId] = 0 });
        await transaction.CommitAsync();
    }
}
