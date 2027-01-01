using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Services;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Api;

// Recherche dans la galaxie : lancer une recherche, en faire un itinéraire, enregistrer ses critères.
[ApiController]
[Route("elite-dangerous/searches")]
public sealed class SearchesController : ControllerBase
{
    // Sans type, les corps célestes : une application installée plus ancienne ne connaît que ceux-là.
    [HttpGet]
    public Task<List<SavedSearchView>> List([FromServices] ListSearchesUseCase listSearchesUseCase, [FromQuery] string type = SearchType.Bodies)
    {
        return listSearchesUseCase.Execute(type);
    }

    [HttpPost]
    public Task<SavedSearchView> Save([FromServices] SaveSearchUseCase saveSearchUseCase, [Required] SavedSearchRequest request)
    {
        return saveSearchUseCase.Execute(request.Name, request.ReadCriteria());
    }

    [HttpPut("{searchId:long}")]
    public Task<SavedSearchView> Update(
        [FromServices] UpdateSearchUseCase updateSearchUseCase, long searchId, [Required] SavedSearchRequest request)
    {
        return updateSearchUseCase.Execute(searchId, request.Name, request.ReadCriteria());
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
        return saveSystemSearchUseCase.Execute(request.Name, request.ReadCriteria());
    }

    [HttpPut("system/{searchId:long}")]
    public Task<SavedSearchView> UpdateSystem(
        [FromServices] UpdateSystemSearchUseCase updateSystemSearchUseCase, long searchId, [Required] SavedSearchRequest request)
    {
        return updateSystemSearchUseCase.Execute(searchId, request.Name, request.ReadCriteria());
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

    // N'enregistre rien.
    [HttpPost("systems")]
    public Task<SystemSearchResult> SearchSystems(
        [FromServices] SearchSystemsUseCase searchSystemsUseCase, [Required] SystemSearchRequest request, CancellationToken cancellationToken)
    {
        return searchSystemsUseCase.Execute(request.Criteria, request.OriginPosition, cancellationToken);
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

// Type : ce qui est cherché, les corps célestes par défaut ; il décide de la forme des critères.
public sealed record SavedSearchRequest([Required, MaxLength(100)] string Name, JsonElement Criteria, string Type = SearchType.Bodies)
{
    public ISearchCriteria ReadCriteria() => SearchCriteriaJson.ReadSent(Type, Criteria);
}

public sealed record BodySearchRequest([Required] BodySearchCriteria Criteria, GalaxyPosition? OriginPosition);

public sealed record SystemSearchRequest([Required] SystemSearchCriteria Criteria, GalaxyPosition? OriginPosition);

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
