using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Lecture tolérante d'un export Spansh : un champ absent ou d'un autre type vaut sa valeur vide.
public static class SpanshJson
{
    // Spansh écrit un id64 tantôt en texte, tantôt en nombre.
    public static long ReadLong(JsonElement element, string property)
    {
        if (!TryGet(element, property, out var value))
        {
            return 0;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt64(out var number) => number,
            JsonValueKind.String when long.TryParse(value.GetString(), out var parsed) => parsed,
            _ => 0,
        };
    }

    public static double ReadDouble(JsonElement element, string property) =>
        TryGet(element, property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    public static string ReadString(JsonElement element, string property) =>
        TryGet(element, property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";

    // Selon la page, Spansh écrit un drapeau en booléen ou en 0 / 1.
    public static bool ReadBool(JsonElement element, string property) =>
        TryGet(element, property, out var value)
        && (value.ValueKind == JsonValueKind.True || (value.ValueKind == JsonValueKind.Number && value.GetDouble() != 0));

    public static List<JsonElement> ReadList(JsonElement element, string property) =>
        TryGet(element, property, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().ToList()
            : [];

    public static bool HasList(JsonElement element, string property) =>
        TryGet(element, property, out var value) && value.ValueKind == JsonValueKind.Array;

    public static bool TryGet(JsonElement element, string property, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out value);
    }

    // Étape du format commun : chaque type y ajoute son propre bloc.
    public static JsonObject Step(long id64, string name, long jumps, double distance) => new()
    {
        ["id64"] = id64,
        ["name"] = name,
        ["jumps"] = jumps,
        ["distance"] = distance,
        ["bodies"] = new JsonArray(),
    };

    // Le type est aussi dans le fichier, pour qu'un export de Tools puisse être importé de nouveau.
    public static string Route(string type, JsonObject parameters, JsonArray steps) => new JsonObject
    {
        ["type"] = type,
        ["parameters"] = parameters,
        ["result"] = steps,
    }.ToJsonString();

    // Départ et arrivée d'une route, d'après ses étapes.
    public static JsonObject EndpointParameters(JsonArray steps) => new()
    {
        ["source"] = StepName(steps, 0),
        ["destination"] = StepName(steps, steps.Count - 1),
    };

    private static string StepName(JsonArray steps, int index) =>
        index >= 0 && index < steps.Count ? steps[index]?["name"]?.GetValue<string>() ?? "" : "";
}
