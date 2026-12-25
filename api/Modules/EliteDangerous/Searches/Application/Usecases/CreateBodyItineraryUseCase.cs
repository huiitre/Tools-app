using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Crée un itinéraire planifié à partir des planètes choisies dans une recherche.
// Départ inconnu de la source (système que personne n'a publié) : la route part du système choisi le plus proche.
public sealed class CreateBodyItineraryUseCase(
    UseCaseAuthorizer authorizer,
    IBodyRoutePlanner planner,
    IItineraryRepository itineraryRepository,
    ILogger<CreateBodyItineraryUseCase> logger
) : SecuredUseCase(authorizer)
{
    private const string Source = "spansh";

    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<CreatedItinerary> Execute(string name, BodyRoute route, CancellationToken cancellationToken)
    {
        route.Validate();
        try
        {
            var planned = route;
            var routeData = await planner.Plan(planned, cancellationToken);
            if (routeData is null && route.FromNearestSystem() is { LeadsSomewhere: true } nearest)
            {
                planned = nearest;
                routeData = await planner.Plan(planned, cancellationToken);
            }
            if (routeData is null)
                throw AppException.Validation("SEARCH_ROUTE_REFUSED", "Spansh ne connaît pas le système de départ ou d'arrivée : indique un système voisin.");
            var ids = await itineraryRepository.SaveAll(CurrentUser.UserId, [Itinerary.Create(routeData, name.Trim(), Source, planned.Type)]);
            return new CreatedItinerary(ids[0], planned.Source);
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            throw AppException.Unavailable("SEARCH_UNAVAILABLE", "Spansh ne répond pas pour le moment, réessaie dans un instant.");
        }
    }
}

// Source : système d'où part vraiment la route.
public sealed record CreatedItinerary(Guid Id, string Source);
