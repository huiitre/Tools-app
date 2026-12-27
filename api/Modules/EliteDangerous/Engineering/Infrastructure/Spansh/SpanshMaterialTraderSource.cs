using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure.Spansh;

// Spansh : `POST /api/stations/search` → { results[] }, la station la plus proche d'abord. Seule la position est envoyée.
public sealed class SpanshMaterialTraderSource(HttpClient httpClient) : IMaterialTraderSource
{
    private static readonly Dictionary<string, string> TraderTypes = new()
    {
        ["RAW_MATERIAL"] = "Raw",
        ["MANUFACTURED_MATERIAL"] = "Manufactured",
        ["ENCODED_MATERIAL"] = "Encoded",
    };

    public async Task<NearestTrader?> FindNearest(string family, GalacticPosition from, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(family, from));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/stations/search", content, "spansh", cancellationToken);
        return document is null ? null : ToTrader(family, document.RootElement);
    }

    // Grande plateforme exigée : tout vaisseau peut s'y poser, et presque tous les courtiers en ont une.
    public static JsonObject ToRequest(string family, GalacticPosition from) => new()
    {
        ["filters"] = new JsonObject
        {
            ["material_trader"] = new JsonObject { ["value"] = new JsonArray(TraderTypes[family]) },
            ["has_large_pad"] = new JsonObject { ["value"] = true },
        },
        ["sort"] = new JsonArray(new JsonObject { ["distance"] = new JsonObject { ["direction"] = "asc" } }),
        ["size"] = 1,
        ["page"] = 0,
        ["reference_coords"] = new JsonObject { ["x"] = from.X, ["y"] = from.Y, ["z"] = from.Z },
    };

    public static NearestTrader? ToTrader(string family, JsonElement root)
    {
        var stations = ReadList(root, "results");
        return stations.Count == 0
            ? null
            : new NearestTrader(family, ReadString(stations[0], "name"), ReadString(stations[0], "system_name"),
                ReadDouble(stations[0], "distance"), ReadDouble(stations[0], "distance_to_arrival"));
    }
}
