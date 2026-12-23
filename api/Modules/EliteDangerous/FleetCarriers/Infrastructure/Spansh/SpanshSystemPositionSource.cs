using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Spansh;

// Spansh : `GET /api/dump/{id64}` → { system: { coords: { x, y, z } } }. Seul l'identifiant du système est envoyé.
public sealed class SpanshSystemPositionSource(HttpClient httpClient, ILogger<SpanshSystemPositionSource> logger) : ISystemPositionSource
{
    public async Task<SystemCoordinates?> Find(long systemAddress, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await GalaxyHttp.GetJson(httpClient, $"api/dump/{systemAddress}", "spansh", cancellationToken);
            return document is not null
                && document.RootElement.TryGetProperty("system", out var system)
                && system.TryGetProperty("coords", out var coords)
                && coords.ValueKind == JsonValueKind.Object
                    ? new SystemCoordinates(coords.GetProperty("x").GetDouble(), coords.GetProperty("y").GetDouble(), coords.GetProperty("z").GetDouble())
                    : null;
        }
        catch (GalaxySourceUnavailableException error)
        {
            // Sans coordonnées, le carrier est enregistré quand même : l'envoi suivant redemandera.
            logger.LogWarning("{Message}", error.Message);
            return null;
        }
    }
}
