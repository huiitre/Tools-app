using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure.Spansh;

// Spansh : `POST /api/stations/search` → { results[] }, chaque station avec tous ses modules et vaisseaux. Seule la position est envoyée.
// La même demande sur `/save` rend { search_reference }, l'identifiant de sa page de résultats.
public sealed class SpanshModuleSellerSource(HttpClient httpClient) : IModuleSellerSource, ISellerSearchPage
{
    // Déjà 1 à 3 Mo de réponse.
    private const int PageSize = 20;

    // 38 systèmes habités à permis le 01/01/2027.
    private const int MaxPermitSystems = 500;

    // Sans les fleet carriers, dont les relevés ont souvent des mois de retard.
    private static readonly string[] StationTypes =
        ["Coriolis Starport", "Orbis Starport", "Ocellus Starport", "Dodec Starport", "Asteroid base", "Planetary Port", "Planetary Outpost"];

    public async Task<List<OutfittingStation>> FindNearest(
        IReadOnlyList<SoughtItem> items, GalacticPosition from, int page, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(items, from, page, false));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/stations/search", content, "spansh", cancellationToken);
        return document is null ? [] : ToStations(document.RootElement);
    }

    public async Task<IReadOnlySet<long>> FindPermitSystems(CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(new JsonObject
        {
            ["filters"] = new JsonObject
            {
                ["needs_permit"] = new JsonObject { ["value"] = true },
                ["population"] = new JsonObject { ["comparison"] = ">=", ["value"] = 1 },
            },
            ["size"] = MaxPermitSystems,
            ["page"] = 0,
        });
        using var document = await GalaxyHttp.PostJson(httpClient, "api/systems/search", content, "spansh", cancellationToken);
        return document is null ? new HashSet<long>() : ReadList(document.RootElement, "results").Select(system => ReadLong(system, "id64")).ToHashSet();
    }

    public async Task<string> Create(IReadOnlyList<SoughtItem> items, GalacticPosition from, bool fleetCarriers, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(items, from, 0, fleetCarriers));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/stations/search/save", content, "spansh", cancellationToken);
        var reference = document is null ? "" : ReadString(document.RootElement, "search_reference");
        if (reference.Length == 0) throw new GalaxySourceUnavailableException("spansh", "recherche non enregistrée");
        return $"{SpanshKnownBodiesSource.BaseUrl}stations/search/{reference}/1";
    }

    // Grande plateforme exigée : tout vaisseau peut s'y poser.
    public static JsonObject ToRequest(IReadOnlyList<SoughtItem> items, GalacticPosition from, int page, bool fleetCarriers)
    {
        var filters = new JsonObject { ["has_large_pad"] = new JsonObject { ["value"] = true } };
        if (!fleetCarriers) filters["type"] = new JsonObject { ["value"] = ToArray(StationTypes) };
        var modules = items.OfType<SoughtModule>().Select(ToFilter).ToArray();
        if (modules.Length > 0) filters["modules"] = new JsonArray(modules);
        // En liste, comme les modules : la page de Spansh plante sur la forme { value } que son API accepte pourtant.
        var ships = items.OfType<SoughtShip>().Select(JsonNode (ship) => new JsonObject { ["name"] = ToArray([ship.Name]) }).ToArray();
        if (ships.Length > 0) filters["ships"] = new JsonArray(ships);

        return new JsonObject
        {
            ["filters"] = filters,
            ["sort"] = new JsonArray(new JsonObject { ["distance"] = new JsonObject { ["direction"] = "asc" } }),
            ["size"] = PageSize,
            ["page"] = page,
            ["reference_coords"] = new JsonObject { ["x"] = from.X, ["y"] = from.Y, ["z"] = from.Z },
        };
    }

    public static List<OutfittingStation> ToStations(JsonElement root) =>
        [.. ReadList(root, "results").Select(station => new OutfittingStation(
            ReadString(station, "name"), ReadString(station, "system_name"), ReadLong(station, "system_id64"), ReadDouble(station, "distance"), ReadDouble(station, "distance_to_arrival"),
            LargestPad(station), ReadDate(station, "outfitting_updated_at"),
            ReadList(station, "modules").Select(module => ReadString(module, "ed_symbol"))
                .Concat(ReadList(station, "ships").Select(ship => ReadString(ship, "symbol")))
                .Select(symbol => symbol.ToLowerInvariant()).ToHashSet()))];

    private static string LargestPad(JsonElement station) =>
        ReadDouble(station, "large_pads") > 0 ? "L"
        : ReadDouble(station, "medium_pads") > 0 ? "M"
        : ReadDouble(station, "small_pads") > 0 ? "S"
        : "";

    private static JsonNode ToFilter(SoughtModule module)
    {
        var names = module.Names.Union(module.Names.Select(SpanshName)).ToList();
        var filter = new JsonObject
        {
            ["name"] = ToArray(names),
            ["class"] = ToArray([module.Class.ToString(CultureInfo.InvariantCulture)]),
        };
        // Un module que Spansh nomme autrement n'y a pas toujours le même calibre.
        if (names.Count == module.Names.Count) filter["rating"] = ToArray([module.Rating]);
        return filter;
    }

    // Second nom que Spansh donne à certains modules, selon la date du relevé.
    private static string SpanshName(string name) =>
        name == "Vessel Hangar" ? "Fighter Hangar" : name.Replace("MkII ", "Mk II ");

    private static JsonArray ToArray(IEnumerable<string> values) => new([.. values.Select(value => (JsonNode)value)]);

    private static DateTimeOffset? ReadDate(JsonElement element, string property) =>
        DateTimeOffset.TryParse(ReadString(element, property), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date : null;
}
