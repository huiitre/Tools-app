using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Enregistre un nouveau projet de vaisseau et met ses améliorations à faire dans la wishlist.
public sealed class AddShipBuildUseCase(
    UseCaseAuthorizer authorizer,
    IOutfittingCatalogue catalogue,
    IShipBuildRepository repository,
    BuildWishlist buildWishlist,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<ShipBuild> Execute(NewShipBuild build)
    {
        var ship = ShipModelFinder.Find(await catalogue.Read(), build.Ship);
        await using var transaction = await transactionManager.BeginAsync();
        var added = await repository.Add(CurrentUser.UserId, build with { Name = build.Name.Trim(), Ship = ship.Symbol })
            ?? throw AppException.NotFound("ENGINEERING_COMMANDER_UNKNOWN", "Commandant inconnu : laisse Tools lire le journal du jeu.");
        await buildWishlist.Update(CurrentUser.UserId, added, []);
        await transaction.CommitAsync();
        return added;
    }
}
