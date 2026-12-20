using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure;

// Ramène un itinéraire touristique Spansh au format Road to Riches de Spansh (export R2R), le seul que lit le suivi d'itinéraire.
public static class SpanshTouristRouteConverter
{
    public static bool IsTouristRoute(JsonElement result) =>
        result.ValueKind == JsonValueKind.Object
        && result.TryGetProperty("system_jumps", out var jumps)
        && jumps.ValueKind == JsonValueKind.Array;

    public static string Convert(JsonElement root, JsonElement result)
    {
        var systems = new JsonArray();
        foreach (var jump in result.GetProperty("system_jumps").EnumerateArray())
        {
            systems.Add(ConvertSystem(jump));
        }

        var converted = new JsonObject
        {
            ["parameters"] = ConvertParameters(root, result),
            ["result"] = systems,
        };

        if (root.TryGetProperty("job", out var job) && job.ValueKind == JsonValueKind.String)
        {
            converted["job"] = job.GetString();
        }

        return converted.ToJsonString();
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

    // Spansh écrit l'id64 d'un système en texte et celui d'un corps en nombre.
    private static long ReadLong(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return 0;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetInt64(),
            JsonValueKind.String when long.TryParse(value.GetString(), out var parsed) => parsed,
            _ => 0,
        };
    }

    private static double ReadDouble(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : 0;

    private static string ReadString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
}
