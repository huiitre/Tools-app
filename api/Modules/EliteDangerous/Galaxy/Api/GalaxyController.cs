using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Api;

// Ce que les bases de la galaxie savent d'un système avant le scan du commandant (Spansh, EDSM, EDGalaxyData).
[ApiController]
[Route("elite-dangerous/systems/{id64:long}")]
public class GalaxyController : ControllerBase
{
    // 204 : aucune source ne connaît d'astre dans ce système.
    [HttpGet("bodies")]
    public async Task<ActionResult<KnownSystemView>> GetKnownBodies(
        [FromServices] GetKnownBodiesUseCase getKnownBodiesUseCase,
        long id64,
        CancellationToken cancellationToken
    )
    {
        var system = await getKnownBodiesUseCase.Execute(id64, cancellationToken);
        return system is null ? NoContent() : system;
    }

    // bodyIds : « 3,7,12 », dans l'ordre de priorité, 6 au plus.
    [HttpGet("footfall")]
    public Task<List<BodyFootfallView>> GetFootfall(
        [FromServices] GetBodiesFootfallUseCase getBodiesFootfallUseCase,
        long id64,
        [FromQuery] string bodyIds,
        CancellationToken cancellationToken
    )
    {
        var ids = bodyIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => int.TryParse(id, out var value) ? value : -1)
            .Where(id => id >= 0)
            .ToList();
        return getBodiesFootfallUseCase.Execute(id64, ids, cancellationToken);
    }

    // 204 : aucun système habité trouvé.
    [HttpGet("/elite-dangerous/systems/nearest-inhabited")]
    public async Task<ActionResult<InhabitedSystemView>> GetNearestInhabited(
        [FromServices] GetNearestInhabitedSystemUseCase getNearestInhabitedSystemUseCase,
        [FromQuery] double x,
        [FromQuery] double y,
        [FromQuery] double z,
        CancellationToken cancellationToken
    )
    {
        var system = await getNearestInhabitedSystemUseCase.Execute(new GalacticPosition(x, y, z), cancellationToken);
        return system is null ? NoContent() : system;
    }
}
