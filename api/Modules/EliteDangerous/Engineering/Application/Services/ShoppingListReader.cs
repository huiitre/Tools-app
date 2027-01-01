using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;

// Liste de courses de chaque commandant d'un utilisateur. Les droits sont contrôlés par le use case appelant.
public sealed class ShoppingListReader(
    ICommanderStateRepository repository,
    IEngineeringWishlistRepository wishlistRepository,
    ICraftWishRepository craftWishRepository,
    IEngineeringCatalogue catalogue,
    ITradePlanner tradePlanner,
    ITradeMemory tradeMemory)
{
    // shipId et buildId absents : toute la wishlist.
    public async Task<List<ShoppingList>> Read(long userId, int? shipId = null, long? buildId = null)
    {
        var states = await repository.FindAllByUserId(userId);
        var wishlist = (await wishlistRepository.FindAllByUserId(userId)).ToLookup(line => line.CommanderFid);
        var wishes = (await craftWishRepository.FindAllByUserId(userId)).ToLookup(wish => wish.CommanderFid);
        var references = new ShoppingReferences(
            new BlueprintIndex(await catalogue.FindShipBlueprints()), await catalogue.FindCraftRecipes(), await catalogue.FindTraderMaterials());
        return
        [
            .. states
                .Select(state => ShoppingNeeds.Of(state, [.. wishlist[state.CommanderFid]], [.. wishes[state.CommanderFid]], shipId, references, buildId))
                .Select(needs => WithTrades(needs, new ShoppingView(userId, needs.State.CommanderFid, shipId, buildId)))
        ];
    }

    private ShoppingList WithTrades(ShoppingNeeds needs, ShoppingView view)
    {
        var announced = tradeMemory.Find(view)?.ToKeep(needs.Problem) ?? [];
        var followed = needs with { Problem = needs.Problem with { Announced = announced } };
        var list = followed.With(tradePlanner.Plan(followed.Problem));
        tradeMemory.Save(view, new AnnouncedTrades(list.Trades, followed.Problem.Stock));
        return list;
    }
}
