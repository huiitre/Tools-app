using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

// Suit une route calculée par PlanCarrierRouteUseCase, telle que le commandant l'a vue.
public sealed class FollowPlannedCarrierRouteUseCase(UseCaseAuthorizer authorizer, CarrierRouteFollower routeFollower) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<FleetCarrierView> Execute(long fleetCarrierId, List<CarrierRouteStep> steps)
    {
        if (steps.Count < 2 || steps.Exists(step => step.SystemAddress <= 0 || string.IsNullOrWhiteSpace(step.SystemName)))
            throw AppException.Validation("FLEET_CARRIER_ROUTE_INVALID", "Cet itinéraire de fleet carrier est incomplet.");

        return routeFollower.Follow(fleetCarrierId, CurrentUser.UserId, steps);
    }
}
