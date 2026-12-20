using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// EDSM : `GET /api-system-v1/bodies?systemId64=` → { name, bodies[] }, `{}` si le système est inconnu. Pas de signaux.
public sealed class EdsmKnownBodiesSource(HttpClient httpClient) : IKnownBodiesSource
{
    public const string BaseUrl = "https://www.edsm.net/";

    public string Name => "edsm";

    public async Task<KnownSystemView?> FindSystem(long id64, CancellationToken cancellationToken)
    {
        using var document = await GalaxyHttp.GetJson(httpClient, $"api-system-v1/bodies?systemId64={id64}", Name, cancellationToken);
        if (document is null || document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("bodies", out _)) return null;
        return EdsmStyleBodyReader.ReadSystem(document.RootElement, id64, Name);
    }
}
