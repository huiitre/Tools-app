using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

// Calcule une route avec le réservoir et le chargement du moment, sans rien enregistrer.
public sealed class PlanCarrierRouteUseCase(
    UseCaseAuthorizer authorizer,
    IFleetCarrierRepository fleetCarrierRepository,
    ICarrierRoutePlanner planner,
    ILogger<PlanCarrierRouteUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<PlannedCarrierRoute> Execute(long fleetCarrierId, string? source, List<string> destinations, CancellationToken cancellationToken)
    {
        var carrier = (await fleetCarrierRepository.FindAllByUserId(CurrentUser.UserId)).Find(item => item.Id == fleetCarrierId)
            ?? throw AppException.NotFound("FLEET_CARRIER_NOT_FOUND", "Fleet carrier introuvable.");
        var plan = CarrierRoutePlan.For(carrier, source, destinations);
        try
        {
            var planned = await planner.Plan(plan, cancellationToken)
                ?? throw AppException.Validation("FLEET_CARRIER_PLAN_REFUSED", "Spansh ne connaît pas un des systèmes : vérifie les noms, ou prends un système voisin.");
            if (planned.Jumps < 1)
                throw AppException.Validation("FLEET_CARRIER_PLAN_INVALID", "Le départ et l'arrivée sont le même système.");

            return planned;
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("FLEET_CARRIER_PLAN_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}
