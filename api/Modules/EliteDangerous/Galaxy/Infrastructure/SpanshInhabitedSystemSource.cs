using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// Spansh : `POST /api/systems/search` → { results: [ { name, distance } ] }. Seule la position est envoyée.
public sealed class SpanshInhabitedSystemSource(HttpClient httpClient) : IInhabitedSystemSource
{
    private const long MaxPopulation = 1_000_000_000_000;

    public async Task<InhabitedSystemView?> FindNearest(GalacticPosition from, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(from));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/systems/search", content, "spansh", cancellationToken);
        return document is null ? null : ToSystem(document.RootElement);
    }

    public static JsonObject ToRequest(GalacticPosition from) => new()
    {
        ["filters"] = new JsonObject
        {
            ["population"] = new JsonObject { ["comparison"] = "<=>", ["value"] = new JsonArray(1, MaxPopulation) },
        },
        ["sort"] = new JsonArray(new JsonObject { ["distance"] = new JsonObject { ["direction"] = "asc" } }),
        ["size"] = 1,
        ["page"] = 0,
        ["reference_coords"] = new JsonObject { ["x"] = from.X, ["y"] = from.Y, ["z"] = from.Z },
    };

    public static InhabitedSystemView? ToSystem(JsonElement root) =>
        ReadList(root, "results").Select(system => new InhabitedSystemView(ReadString(system, "name"), ReadDouble(system, "distance"))).FirstOrDefault();
}
