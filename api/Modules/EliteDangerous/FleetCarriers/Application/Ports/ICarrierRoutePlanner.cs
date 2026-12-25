using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;

// Calcule une route de fleet carrier, saut par saut.
public interface ICarrierRoutePlanner
{
    // Null si un des systèmes est inconnu. Lève GalaxySourceUnavailableException si le calcul est impossible.
    Task<PlannedCarrierRoute?> Plan(CarrierRoutePlan plan, CancellationToken cancellationToken);
}
