using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Liste de courses de chaque commandant de l'utilisateur, pour toute sa wishlist ou pour un seul vaisseau ou projet.
public sealed class ListShoppingListsUseCase(
    UseCaseAuthorizer authorizer,
    ICommanderEngineeringRepository repository,
    IEngineeringWishlistRepository wishlistRepository,
    ICraftWishRepository craftWishRepository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<ShoppingList>> Execute(int? shipId, long? buildId)
    {
        var states = await repository.FindAllByUserId(CurrentUser.UserId);
        var wishlist = (await wishlistRepository.FindAllByUserId(CurrentUser.UserId))
            .ToLookup(line => line.CommanderFid);
        var wishes = (await craftWishRepository.FindAllByUserId(CurrentUser.UserId)).ToLookup(wish => wish.CommanderFid);
        var references = new ShoppingReferences(
            new BlueprintIndex(await catalogue.FindShipBlueprints()), await catalogue.FindCraftRecipes(), await catalogue.FindTraderMaterials());
        return [.. states.Select(state => ShoppingList.Of(state, [.. wishlist[state.CommanderFid]], [.. wishes[state.CommanderFid]], shipId, references, buildId))];
    }
}
