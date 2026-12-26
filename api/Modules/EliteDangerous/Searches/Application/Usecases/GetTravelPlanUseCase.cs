using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Où en est le calcul d'un trajet, et ce qu'il donne une fois terminé.
public sealed class GetTravelPlanUseCase(
    UseCaseAuthorizer authorizer,
    ITravelRoutePlanner planner,
    ILogger<GetTravelPlanUseCase> logger
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<TravelPlanView> Execute(Guid jobId, CancellationToken cancellationToken)
    {
        try
        {
            var progress = await planner.Read(jobId, cancellationToken);
            if (!progress.Finished) return new TravelPlanView(false, null);
            if (progress.Travel is not { } travel)
                throw AppException.Validation("SEARCH_TRAVEL_IMPOSSIBLE", "Spansh ne trouve aucune route avec ce vaisseau.");

            return new TravelPlanView(true, new TravelSummary(
                travel.Source, travel.Destination, travel.Jumps, travel.Neutrons, travel.Refuels, travel.DistanceLy));
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("SEARCH_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

// Travel null tant que le calcul n'est pas terminé.
public sealed record TravelPlanView(bool Finished, TravelSummary? Travel);

public sealed record TravelSummary(string Source, string Destination, int Jumps, int Neutrons, int Refuels, double DistanceLy);
