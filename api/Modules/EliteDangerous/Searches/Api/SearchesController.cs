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
}

public sealed record SavedSearchRequest([Required, MaxLength(100)] string Name, [Required] BodySearchCriteria Criteria);

public sealed record BodySearchRequest([Required] BodySearchCriteria Criteria, GalaxyPosition? OriginPosition);

public sealed record BodyItineraryRequest(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(100)] string Source,
    [MaxLength(100)] string? Destination,
    double Range,
    [Required] List<RouteSystem> Systems);
