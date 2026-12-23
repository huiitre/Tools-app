using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class ImportCarrierRouteUseCase(
    UseCaseAuthorizer authorizer,
    IFleetCarrierRepository fleetCarrierRepository,
    ICarrierRouteReader routeReader,
    FleetCarrierSettingsReader settingsReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    // Un seul itinéraire à la fois : celui-ci remplace le précédent.
    public async Task<FleetCarrierView> Execute(long fleetCarrierId, byte[] fileContent, string fileName)
    {
        var steps = routeReader.Read(fileContent, fileName);
        var updated = await fleetCarrierRepository.Update(fleetCarrierId, CurrentUser.UserId, carrier => Follow(carrier, steps))
            ?? throw AppException.NotFound("FLEET_CARRIER_NOT_FOUND", "Fleet carrier introuvable.");
        var settings = await settingsReader.For(CurrentUser.UserId);

        return FleetCarrierView.From(updated, settings.BalanceThresholdMonths, DateTime.UtcNow);
    }

    private static FleetCarrier Follow(FleetCarrier carrier, List<CarrierRouteStep> steps)
    {
        var route = CarrierRoute.Start(steps, carrier.Position?.SystemAddress);
        if (route.IsComplete)
            throw AppException.Validation("FLEET_CARRIER_ROUTE_ALREADY_DONE", "Le fleet carrier est déjà à la destination de cet itinéraire.");

        return carrier.Follow(route);
    }
}
