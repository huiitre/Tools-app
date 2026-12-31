using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Views;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Api;

[ApiController]
[Route("elite-dangerous/powerplay")]
public sealed class PowerplayController : ControllerBase
{
    // system : ce système seulement, sans tenir compte des autres critères. Départ : x, y et z ensemble, sinon le nom d'un système.
    [HttpGet("systems")]
    public Task<PowerplaySearchResultView> SearchSystems(
        [FromServices] SearchPowerplaySystemsUseCase searchPowerplaySystemsUseCase,
        [FromQuery, BindRequired] string power,
        [FromQuery, BindRequired] PowerplayObjective objective,
        [FromQuery] string[] states,
        [FromQuery] StationService? service,
        [FromQuery] bool inSpace,
        [FromQuery] bool avoidAnarchy,
        [FromQuery, MaxLength(100)] string? system,
        [FromQuery, MaxLength(100)] string? origin,
        [FromQuery] double? x,
        [FromQuery] double? y,
        [FromQuery] double? z)
    {
        var position = x is { } px && y is { } py && z is { } pz ? new GalacticPosition(px, py, pz) : null;
        return searchPowerplaySystemsUseCase.Execute(new PowerplaySearch(power, objective, states, service, inSpace, avoidAnarchy), system, origin, position);
    }
}
