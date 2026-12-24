using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Liste de courses de chaque commandant de l'utilisateur, pour toute sa wishlist ou pour un seul vaisseau.
public sealed class ListShoppingListsUseCase(
    UseCaseAuthorizer authorizer,
    ICommanderEngineeringRepository repository,
    IEngineeringWishlistRepository wishlistRepository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<ShoppingList>> Execute(int? shipId)
    {
        var states = await repository.FindAllByUserId(CurrentUser.UserId);
        var wishlist = (await wishlistRepository.FindAllByUserId(CurrentUser.UserId))
            .Where(line => shipId is null || line.ShipId == shipId)
            .ToLookup(line => line.CommanderFid);
        var blueprints = await catalogue.FindShipBlueprints();
        return [.. states.Select(state => ShoppingList.Of(state, [.. wishlist[state.CommanderFid]], blueprints))];
    }
}
