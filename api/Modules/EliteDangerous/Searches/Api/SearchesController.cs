using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Api;

// Recherche dans la galaxie : lancer une recherche, en faire un itinéraire, enregistrer ses critères.
[ApiController]
[Route("elite-dangerous/searches")]
public sealed class SearchesController : ControllerBase
{
    [HttpGet]
    public Task<List<SavedSearchView>> List([FromServices] ListSearchesUseCase listSearchesUseCase)
    {
        return listSearchesUseCase.Execute();
    }

    [HttpPost]
    public Task<SavedSearchView> Save([FromServices] SaveSearchUseCase saveSearchUseCase, [Required] SavedSearchRequest request)
    {
        return saveSearchUseCase.Execute(request.Name, request.Criteria);
    }

    [HttpPut("{searchId:long}")]
    public Task<SavedSearchView> Update(
        [FromServices] UpdateSearchUseCase updateSearchUseCase, long searchId, [Required] SavedSearchRequest request)
    {
        return updateSearchUseCase.Execute(searchId, request.Name, request.Criteria);
    }

    [HttpDelete("{searchId:long}")]
    public async Task<IActionResult> Delete([FromServices] DeleteSearchUseCase deleteSearchUseCase, long searchId)
    {
        await deleteSearchUseCase.Execute(searchId);
        return NoContent();
    }

    [HttpPost("system")]
    public Task<SavedSearchView> SaveSystem(
        [FromServices] SaveSystemSearchUseCase saveSystemSearchUseCase, [Required] SavedSearchRequest request)
    {
        return saveSystemSearchUseCase.Execute(request.Name, request.Criteria);
    }

    [HttpPut("system/{searchId:long}")]
    public Task<SavedSearchView> UpdateSystem(
        [FromServices] UpdateSystemSearchUseCase updateSystemSearchUseCase, long searchId, [Required] SavedSearchRequest request)
    {
        return updateSystemSearchUseCase.Execute(searchId, request.Name, request.Criteria);
    }

    [HttpDelete("system/{searchId:long}")]
    public async Task<IActionResult> DeleteSystem([FromServices] DeleteSystemSearchUseCase deleteSystemSearchUseCase, long searchId)
    {
        await deleteSystemSearchUseCase.Execute(searchId);
        return NoContent();
    }

    // Vide sous 3 caractères ou si la source ne répond pas.
    [HttpGet("system-names")]
    public Task<List<string>> SystemNames(
        [FromServices] SuggestSystemNamesUseCase suggestSystemNamesUseCase, [FromQuery] string? q, CancellationToken cancellationToken)
    {
        return suggestSystemNamesUseCase.Execute(q, cancellationToken);
    }

    // N'enregistre rien.
    [HttpPost("bodies")]
    public Task<BodySearchResult> SearchBodies(
        [FromServices] SearchBodiesUseCase searchBodiesUseCase, [Required] BodySearchRequest request, CancellationToken cancellationToken)
    {
        return searchBodiesUseCase.Execute(request.Criteria, request.OriginPosition, cancellationToken);
    }

    [HttpPost("bodies/itinerary")]
    public Task<CreatedItinerary> CreateItinerary(
        [FromServices] CreateBodyItineraryUseCase createBodyItineraryUseCase, [Required] BodyItineraryRequest request, CancellationToken cancellationToken)
    {
        var route = new BodyRoute(request.Source, request.Destination, request.Range, request.Systems);
        return createBodyItineraryUseCase.Execute(request.Name, route, cancellationToken);
    }

    // Lance le calcul d'un trajet, trop long pour une seule requête : le client en relit ensuite l'état.
    [HttpPost("travel")]
    public Task<StartedTravelPlan> StartTravelPlan(
        [FromServices] StartTravelPlanUseCase startTravelPlanUseCase, [Required] TravelPlanRequest request, CancellationToken cancellationToken)
    {
        var travel = new TravelRequest(request.Source, request.Destination, request.UseNeutrons, request.RefuelEverywhere, request.Cargo);
        return startTravelPlanUseCase.Execute(request.CommanderFid, request.ShipId, travel, cancellationToken);
    }

    [HttpGet("travel/{jobId:guid}")]
    public Task<TravelPlanView> GetTravelPlan(
        [FromServices] GetTravelPlanUseCase getTravelPlanUseCase, Guid jobId, CancellationToken cancellationToken)
    {
        return getTravelPlanUseCase.Execute(jobId, cancellationToken);
    }

    [HttpPost("travel/{jobId:guid}/itinerary")]
    public Task<CreatedItinerary> CreateTravelItinerary(
        [FromServices] CreateTravelItineraryUseCase createTravelItineraryUseCase, Guid jobId, CancellationToken cancellationToken)
    {
        return createTravelItineraryUseCase.Execute(jobId, cancellationToken);
    }
}

public sealed record SavedSearchRequest([Required, MaxLength(100)] string Name, [Required] BodySearchCriteria Criteria);

public sealed record BodySearchRequest([Required] BodySearchCriteria Criteria, GalaxyPosition? OriginPosition);

public sealed record BodyItineraryRequest(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(100)] string Source,
    [MaxLength(100)] string? Destination,
    double Range,
    [Required] List<RouteSystem> Systems);

// Cargo : tonnes à bord.
public sealed record TravelPlanRequest(
    [Required, MaxLength(50)] string CommanderFid,
    int ShipId,
    [Required, MaxLength(100)] string Source,
    [Required, MaxLength(100)] string Destination,
    bool UseNeutrons,
    bool RefuelEverywhere,
    int Cargo);
