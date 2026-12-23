using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Plans et expérimentaux de vaisseau, avec ingrédients, ingénieurs et effets par grade.
public sealed class ListShipBlueprintsUseCase(
    UseCaseAuthorizer authorizer,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<Blueprint>> Execute() => catalogue.FindShipBlueprints();
}
