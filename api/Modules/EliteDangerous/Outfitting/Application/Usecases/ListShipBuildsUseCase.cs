using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Projets de vaisseaux de l'utilisateur.
public sealed class ListShipBuildsUseCase(
    UseCaseAuthorizer authorizer,
    IShipBuildRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<ShipBuild>> Execute() => repository.FindAllByUserId(CurrentUser.UserId);
}
