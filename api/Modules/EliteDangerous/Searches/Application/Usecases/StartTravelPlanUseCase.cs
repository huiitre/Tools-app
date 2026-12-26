using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Lance le calcul d'un trajet avec un vaisseau du commandant, sans rien enregistrer.
public sealed class StartTravelPlanUseCase(
    UseCaseAuthorizer authorizer,
    FleetShipReader fleetShips,
    ITravelRoutePlanner planner,
    ILogger<StartTravelPlanUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<StartedTravelPlan> Execute(string commanderFid, int shipId, TravelRequest request, CancellationToken cancellationToken)
    {
        var ship = await fleetShips.Read(CurrentUser.UserId, commanderFid, shipId);
        var plan = TravelPlan.For(request, ship.Statistics);
        try
        {
            var jobId = await planner.Start(plan, cancellationToken)
                ?? throw AppException.Validation("SEARCH_TRAVEL_REFUSED", "Spansh ne connaît pas le système de départ ou d'arrivée : vérifie les noms, ou prends un système voisin.");
            return new StartedTravelPlan(jobId);
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("SEARCH_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

public sealed record StartedTravelPlan(Guid JobId);
