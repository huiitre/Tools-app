using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class ImportCarrierRouteUseCase(
    UseCaseAuthorizer authorizer,
    ICarrierRouteReader routeReader,
    CarrierRouteFollower routeFollower
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<FleetCarrierView> Execute(long fleetCarrierId, byte[] fileContent, string fileName) =>
        routeFollower.Follow(fleetCarrierId, CurrentUser.UserId, routeReader.Read(fileContent, fileName));
}
