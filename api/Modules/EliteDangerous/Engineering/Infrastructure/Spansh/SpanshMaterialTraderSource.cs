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
    // Assez pour passer au suivant plusieurs fois ; chaque station pèse environ 100 Ko chez Spansh.
    private const int Wanted = 5;

    private static readonly Dictionary<string, string> TraderTypes = new()
    {
        ["RAW_MATERIAL"] = "Raw",
        ["MANUFACTURED_MATERIAL"] = "Manufactured",
        ["ENCODED_MATERIAL"] = "Encoded",
    };

    public async Task<List<NearestTrader>> FindNearest(string family, GalacticPosition from, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(family, from));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/stations/search", content, "spansh", cancellationToken);
        return document is null ? [] : ToTraders(family, document.RootElement);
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
        ["size"] = Wanted,
        ["page"] = 0,
        ["reference_coords"] = new JsonObject { ["x"] = from.X, ["y"] = from.Y, ["z"] = from.Z },
    };

    public static List<NearestTrader> ToTraders(string family, JsonElement root) =>
    [
        .. ReadList(root, "results").Select(station => new NearestTrader(family, ReadString(station, "name"), ReadString(station, "system_name"),
            ReadDouble(station, "distance"), ReadDouble(station, "distance_to_arrival")))
    ];
}
