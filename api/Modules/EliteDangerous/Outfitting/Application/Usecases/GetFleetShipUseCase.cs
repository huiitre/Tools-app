using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Fiche d'un vaisseau du commandant ; point de départ d'un projet.
public sealed class GetFleetShipUseCase(UseCaseAuthorizer authorizer, FleetShipReader fleetShips) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<BuildSheet> Execute(string commanderFid, int shipId)
    {
        return fleetShips.Read(CurrentUser.UserId, commanderFid, shipId);
    }
}
