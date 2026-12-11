using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Ajoute des objets (une fois chacun, à 1 exemplaire) avec les ingrédients directs de leur recette.
public sealed class AddItemsToWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopItemRepository workshopItemRepository,
    IWorkshopReader workshopReader,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    // Un objet déjà dans l'atelier est ignoré ; rend les seuls objets ajoutés.
    public async Task<List<WorkshopItemView>> Execute(long workshopId, int gameVersionId, IReadOnlyCollection<long> itemIds)
    {
        _ = await workshopRepository.FindOwned(CurrentUser.UserId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();

        var requested = itemIds.Distinct().ToList();
        var existing = await workshopItemRepository.FindExistingItemIds(gameVersionId, requested);
        if (requested.Any(itemId => !existing.Contains(itemId))) throw WorkshopErrors.ItemsInvalid();

        var alreadyInWorkshop = await workshopItemRepository.FindItemIds(workshopId);
        var created = new List<long>();

        await using (var transaction = await transactionManager.BeginAsync())
        {
            foreach (var itemId in requested.Where(itemId => !alreadyInWorkshop.Contains(itemId)))
                created.Add(await workshopItemRepository.AddItem(workshopId, itemId, 1));
            await transaction.CommitAsync();
        }

        return created.Count == 0 ? [] : await workshopReader.GetItems(workshopId, created);
    }
}
