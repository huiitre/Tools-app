using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Api;

// Fleet carrier du commandant : état lu dans le journal du jeu, itinéraire suivi et réglages d'alerte.
[ApiController]
[Route("elite-dangerous/fleet-carriers")]
public class FleetCarriersController : ControllerBase
{
    [HttpGet]
    public Task<List<FleetCarrierView>> List([FromServices] ListFleetCarriersUseCase listFleetCarriersUseCase)
    {
        return listFleetCarriersUseCase.Execute();
    }

    // Rejouable : un relevé plus ancien que celui déjà connu est ignoré.
    [HttpPut("state")]
    public Task<FleetCarrierView> RecordState(
        [FromServices] RecordFleetCarrierUseCase recordFleetCarrierUseCase,
        [Required] FleetCarrierStateRequest request,
        CancellationToken cancellationToken
    )
    {
        return recordFleetCarrierUseCase.Execute(request.CommanderFid, request.CommanderName, request.ToObservation(), cancellationToken);
    }

    [HttpPut("{fleetCarrierId:long}/route")]
    public async Task<FleetCarrierView> ImportRoute(
        [FromServices] ImportCarrierRouteUseCase importCarrierRouteUseCase,
        [FromRoute] long fleetCarrierId,
        [Required] IFormFile file
    )
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content);

        return await importCarrierRouteUseCase.Execute(fleetCarrierId, content.ToArray(), file.FileName);
    }

    // Calcul seulement : rien n'est enregistré.
    [HttpPost("{fleetCarrierId:long}/route/plan")]
    public Task<PlannedCarrierRoute> PlanRoute(
        [FromServices] PlanCarrierRouteUseCase planCarrierRouteUseCase,
        [FromRoute] long fleetCarrierId,
        [Required] CarrierRoutePlanRequest request,
        CancellationToken cancellationToken
    )
    {
        return planCarrierRouteUseCase.Execute(fleetCarrierId, request.Source, request.Destinations, cancellationToken);
    }

    [HttpPut("{fleetCarrierId:long}/route/planned")]
    public Task<FleetCarrierView> FollowPlannedRoute(
        [FromServices] FollowPlannedCarrierRouteUseCase followPlannedCarrierRouteUseCase,
        [FromRoute] long fleetCarrierId,
        [Required] PlannedCarrierRouteRequest request
    )
    {
        return followPlannedCarrierRouteUseCase.Execute(fleetCarrierId, request.Steps);
    }

    [HttpDelete("{fleetCarrierId:long}/route")]
    public async Task<IActionResult> AbandonRoute(
        [FromServices] AbandonCarrierRouteUseCase abandonCarrierRouteUseCase,
        [FromRoute] long fleetCarrierId
    )
    {
        await abandonCarrierRouteUseCase.Execute(fleetCarrierId);

        return NoContent();
    }

    [HttpGet("settings")]
    public Task<FleetCarrierSettingsView> GetSettings([FromServices] GetFleetCarrierSettingsUseCase getFleetCarrierSettingsUseCase)
    {
        return getFleetCarrierSettingsUseCase.Execute();
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings(
        [FromServices] UpdateFleetCarrierSettingsUseCase updateFleetCarrierSettingsUseCase,
        [Required] FleetCarrierSettingsView request
    )
    {
        await updateFleetCarrierSettingsUseCase.Execute(request);

        return NoContent();
    }
}

// DTO entrants : ASP.NET applique ces règles avant d'appeler l'action. Un relevé absent ne change rien.
public sealed record FleetCarrierStateRequest(
    [Required, MaxLength(32)] string CommanderFid,
    [Required, MaxLength(255)] string CommanderName,
    long CarrierId,
    [MaxLength(16)] string? Callsign,
    [MaxLength(255)] string? Name,
    CarrierFinance? Finance,
    CarrierFuelRequest? Fuel,
    CarrierStatus? Status,
    CarrierPosition? Position,
    CarrierShips? Ships,
    CarrierJump? Jump)
{
    public CarrierObservation ToObservation() => new(
        CarrierId,
        Callsign,
        Name,
        Finance,
        Fuel is null ? null : new CarrierFuel(Fuel.Tonnes, false, Fuel.At),
        Status,
        Position,
        Ships,
        Jump);
}

public sealed record CarrierFuelRequest(int Tonnes, DateTime At);

// Source absente : position du carrier. Destinations dans l'ordre du voyage, l'arrivée en dernier.
public sealed record CarrierRoutePlanRequest([MaxLength(100)] string? Source, [Required, MaxLength(CarrierRoutePlan.MaxDestinations)] List<string> Destinations);

public sealed record PlannedCarrierRouteRequest([Required, MaxLength(5000)] List<CarrierRouteStep> Steps);
