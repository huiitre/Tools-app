using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// Spansh : `GET /api/systems/field_values/system_names?q=` → { values: [ noms ] }.
public sealed class SpanshSystemNameSource(HttpClient httpClient) : ISystemNameSource
{
    public async Task<List<string>> Find(string start, CancellationToken cancellationToken)
    {
        using var document = await GalaxyHttp.GetJson(
            httpClient, $"api/systems/field_values/system_names?q={Uri.EscapeDataString(start)}", "spansh", cancellationToken);
        return document is null
            ? []
            : [.. ReadList(document.RootElement, "values").Where(name => name.ValueKind == JsonValueKind.String).Select(name => name.GetString()!)];
    }
}
