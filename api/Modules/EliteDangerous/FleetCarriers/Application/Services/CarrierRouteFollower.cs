using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;

// Un seul itinéraire à la fois : celui-ci remplace le précédent.
public sealed class CarrierRouteFollower(IFleetCarrierRepository fleetCarrierRepository, FleetCarrierSettingsReader settingsReader)
{
    public async Task<FleetCarrierView> Follow(long fleetCarrierId, long userId, List<CarrierRouteStep> steps)
    {
        var updated = await fleetCarrierRepository.Update(fleetCarrierId, userId, carrier => Follow(carrier, steps))
            ?? throw AppException.NotFound("FLEET_CARRIER_NOT_FOUND", "Fleet carrier introuvable.");
        var settings = await settingsReader.For(userId);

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
