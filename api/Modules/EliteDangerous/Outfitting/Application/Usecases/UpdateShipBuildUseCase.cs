using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Enregistre le nom et l'équipement d'un projet, et reporte dans la wishlist les améliorations changées.
public sealed class UpdateShipBuildUseCase(
    UseCaseAuthorizer authorizer,
    IShipBuildRepository repository,
    BuildWishlist buildWishlist,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<ShipBuild> Execute(long buildId, string name, List<BuildModule> modules)
    {
        var previous = await repository.FindById(CurrentUser.UserId, buildId) ?? throw Unknown();
        await using var transaction = await transactionManager.BeginAsync();
        var updated = await repository.Update(CurrentUser.UserId, buildId, name.Trim(), modules) ?? throw Unknown();
        await buildWishlist.Update(CurrentUser.UserId, updated, previous.Modules);
        await transaction.CommitAsync();
        return updated;
    }

    private static AppException Unknown() => AppException.NotFound("SHIP_BUILD_NOT_FOUND", "Projet introuvable.");
}
