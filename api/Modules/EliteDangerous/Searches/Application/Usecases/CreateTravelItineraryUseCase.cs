using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Crée l'itinéraire d'un trajet calculé, relu à sa source : le client n'envoie que l'identifiant du calcul.
public sealed class CreateTravelItineraryUseCase(
    UseCaseAuthorizer authorizer,
    ITravelRoutePlanner planner,
    IItineraryRepository itineraryRepository,
    ILogger<CreateTravelItineraryUseCase> logger
) : SecuredUseCase(authorizer)
{
    // Distingue ces trajets des routes importées : l'application les efface à l'arrivée.
    private const string Source = "tools";

    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<CreatedItinerary> Execute(Guid jobId, CancellationToken cancellationToken)
    {
        try
        {
            var travel = (await planner.Read(jobId, cancellationToken)).Travel
                ?? throw AppException.Validation("SEARCH_TRAVEL_NOT_READY", "Ce trajet n'est pas calculé.");
            var itinerary = Itinerary.Create(travel.RouteData, $"Vers {travel.Destination}", Source, ItineraryType.Travel);
            var ids = await itineraryRepository.SaveAll(CurrentUser.UserId, [itinerary]);
            return new CreatedItinerary(ids[0], travel.Source);
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("SEARCH_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}
