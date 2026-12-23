using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Itinéraire touristique issu d'une recherche de corps : chaque système porte les planètes trouvées.
public static class SpanshTouristRouteConverter
{
    public static bool IsBodySearchRoute(JsonElement result) =>
        ReadList(result, "system_jumps").Any(jump => ReadList(jump, "bodies").Count > 0);

    public static ImportedRoute Convert(JsonElement root, JsonElement result)
    {
        var systems = new JsonArray();
        foreach (var jump in result.GetProperty("system_jumps").EnumerateArray())
        {
            systems.Add(ConvertSystem(jump));
        }

        var converted = new JsonObject
        {
            ["type"] = ItineraryType.Exobiology,
            ["parameters"] = ConvertParameters(root, result),
            ["result"] = systems,
        };

        if (root.TryGetProperty("job", out var job) && job.ValueKind == JsonValueKind.String)
        {
            converted["job"] = job.GetString();
        }

        return new ImportedRoute(ItineraryType.Exobiology, converted.ToJsonString());
    }

    private static JsonObject ConvertSystem(JsonElement jump)
    {
        var bodies = new JsonArray();
        if (jump.TryGetProperty("bodies", out var sourceBodies) && sourceBodies.ValueKind == JsonValueKind.Array)
        {
            foreach (var body in sourceBodies.EnumerateArray())
            {
                bodies.Add(ConvertBody(body));
            }
        }

        return new JsonObject
        {
            ["id64"] = ReadLong(jump, "id64"),
            ["name"] = ReadString(jump, "system"),
            ["jumps"] = ReadLong(jump, "jumps"),
            ["bodies"] = bodies,
        };
    }

    // L'itinéraire touristique ne donne ni le type ni les valeurs d'un corps : ils restent vides.
    private static JsonObject ConvertBody(JsonElement body) => new()
    {
        ["id64"] = ReadLong(body, "id64"),
        ["name"] = ReadString(body, "name"),
        ["subtype"] = "",
        ["distance_to_arrival"] = ReadDouble(body, "distance_to_arrival"),
        ["estimated_scan_value"] = 0,
        ["estimated_mapping_value"] = 0,
    };

    private static JsonObject ConvertParameters(JsonElement root, JsonElement result)
    {
        var parameters = new JsonObject();
        if (!root.TryGetProperty("parameters", out var source) || source.ValueKind != JsonValueKind.Object)
        {
            return parameters;
        }

        if (source.TryGetProperty("source", out var start))
        {
            parameters["source"] = start.ValueKind == JsonValueKind.Object ? ReadString(start, "name") : start.ToString();
        }

        if (source.TryGetProperty("final_destination", out var destination) && destination.ValueKind == JsonValueKind.Object)
        {
            parameters["destination"] = ReadString(destination, "name");
        }

        if (result.TryGetProperty("range", out var range))
        {
            parameters["range"] = range.ToString();
        }

        return parameters;
    }
}
