using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Crafter un ingrédient : ses propres ingrédients rejoignent l'atelier, et il compte comme obtenu en totalité.
public sealed class CraftIngredientUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopItemRepository workshopItemRepository,
    IWorkshopReader workshopReader,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    // Rend les sous-ingrédients ajoutés, quantités pour un seul craft.
    public async Task<List<WorkshopIngredientView>> Execute(long workshopId, long workshopItemId, long ingredientId)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        var item = await workshopItemRepository.FindItem(workshopId, workshopItemId) ?? throw WorkshopErrors.WorkshopItemNotFound();
        if (!item.IngredientsById.TryGetValue(ingredientId, out var ingredient)) throw WorkshopErrors.IngredientNotFound();

        var quantities = item.Quantities();
        if (quantities.IsCrafted(ingredient)) throw WorkshopErrors.IngredientAlreadyCrafted();

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await workshopItemRepository.AddSubIngredients(workshopItemId, ingredientId, ingredient.ItemId);
            await workshopItemRepository.UpdateObtained(new Dictionary<long, long> { [ingredientId] = quantities.Required(ingredient) });
            await transaction.CommitAsync();
        }

        var items = await workshopReader.GetItems(workshopId, [workshopItemId]);
        return items[0].Ingredients
            .Where(subIngredient => subIngredient.ParentIngredientId == ingredientId)
            .Select(subIngredient => subIngredient with { QuantityRequired = subIngredient.Item.Quantity ?? 0 })
            .ToList();
    }
}
