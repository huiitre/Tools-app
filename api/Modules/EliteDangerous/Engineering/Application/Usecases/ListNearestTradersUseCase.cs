using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Courtiers les plus proches, dans l'ordre, pour chaque famille qui a un échange à faire ; sans échange, rien n'est cherché.
public sealed class ListNearestTradersUseCase(
    UseCaseAuthorizer authorizer,
    ShoppingListReader shoppingListReader,
    NearestTraderFinder nearestTraderFinder
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<NearestTrader>> Execute(GalacticPosition from, CancellationToken cancellationToken)
    {
        var shoppingLists = await shoppingListReader.Read(CurrentUser.UserId);
        var families = shoppingLists.SelectMany(shopping => shopping.Trades).Select(trade => trade.Family).Distinct();
        var traders = await Task.WhenAll(families.Select(family => nearestTraderFinder.Find(family, from, cancellationToken)));
        return [.. traders.SelectMany(found => found)];
    }
}
