using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// Spansh : `GET /api/dump/{id64}` → { system: { name, bodies[] } }, 404 si le système est inconnu.
public sealed class SpanshKnownBodiesSource(HttpClient httpClient) : IKnownBodiesSource
{
    public const string BaseUrl = "https://spansh.co.uk/";

    public string Name => "spansh";

    public async Task<KnownSystemView?> FindSystem(long id64, CancellationToken cancellationToken)
    {
        using var document = await GalaxyHttp.GetJson(httpClient, $"api/dump/{id64}", Name, cancellationToken);
        if (document is null || !document.RootElement.TryGetProperty("system", out var system)) return null;
        return EdsmStyleBodyReader.ReadSystem(system, id64, Name);
    }
}
