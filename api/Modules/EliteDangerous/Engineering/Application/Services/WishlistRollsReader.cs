using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;

// Wishlist d'un utilisateur avec les essais à prévoir selon ses rangs. Les droits sont contrôlés par le use case appelant.
public sealed class WishlistRollsReader(
    ICommanderStateRepository repository,
    IEngineeringWishlistRepository wishlistRepository,
    IEngineeringCatalogue catalogue)
{
    public async Task<List<WishlistLine>> ReadByProject(long userId)
    {
        var wishlist = await wishlistRepository.FindAllByUserId(userId);
        var standings = await Standings(userId);
        var blueprints = new BlueprintIndex(await catalogue.FindShipBlueprints());
        return
        [
            .. wishlist.GroupBy(line => line.CommanderFid)
                .SelectMany(lines => RollPlan.ByProject(lines, blueprints, standings.GetValueOrDefault(lines.Key)))
                .OrderBy(line => line.Id)
        ];
    }

    // changed remplace la ligne enregistrée ; les autres lignes du même vaisseau ou projet, ou de toute la wishlist, gardent leur ordre.
    public async Task<List<int>> RollsOf(long userId, WishlistLine changed, bool wholeWishlist)
    {
        var lines = (await wishlistRepository.FindAllByUserId(userId))
            .Where(line => line.CommanderFid == changed.CommanderFid
                && (wholeWishlist || (line.ShipId == changed.ShipId && line.BuildId == changed.BuildId)))
            .Select(line => line.Id == changed.Id ? changed : line);
        var standings = await Standings(userId);
        return RollPlan.Of(lines, new BlueprintIndex(await catalogue.FindShipBlueprints()), standings.GetValueOrDefault(changed.CommanderFid))[changed.Id].Rolls;
    }

    private async Task<Dictionary<string, EngineerStandings?>> Standings(long userId) =>
        (await repository.FindAllByUserId(userId)).ToDictionary(state => state.CommanderFid, state => state.Engineers);
}
