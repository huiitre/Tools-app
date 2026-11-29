using System.Globalization;
using System.Text.Json;

namespace Tools.Api.Modules.Palworld.Common.Infrastructure;

// Lecture tolérante des JSON de l'extracteur : une propriété absente et une propriété à null se
// valent, une valeur du mauvais type ne fait jamais échouer la lecture. C'est le comportement
// qu'avait le lecteur Java ; les fichiers en dépendent (nombres parfois écrits en texte, etc.).
public static class PalworldJson
{
    public static JsonElement? Child(this JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? value
            : null;

    public static IEnumerable<JsonElement> Items(this JsonElement? element) =>
        element is { ValueKind: JsonValueKind.Array } array ? array.EnumerateArray() : [];

    public static IEnumerable<JsonElement> Items(this JsonElement element) => ((JsonElement?)element).Items();

    public static IEnumerable<JsonProperty> Fields(this JsonElement? element) =>
        element is { ValueKind: JsonValueKind.Object } obj ? obj.EnumerateObject() : [];

    public static string? Text(this JsonElement element, string name) => AsText(element.Child(name));

    public static string? AsText(JsonElement? value) => value switch
    {
        null => null,
        { ValueKind: JsonValueKind.String } text => text.GetString(),
        { ValueKind: JsonValueKind.Object or JsonValueKind.Array } => string.Empty,
        { } other => other.GetRawText()
    };

    public static int? Int(this JsonElement element, string name) => AsInt(element.Child(name));

    public static int IntOr(this JsonElement element, string name, int fallback) =>
        AsInt(element.Child(name)) ?? fallback;

    public static int? AsInt(JsonElement? value) => value switch
    {
        null => null,
        { ValueKind: JsonValueKind.Number } number => number.TryGetInt32(out var integer) ? integer : (int)number.GetDouble(),
        { ValueKind: JsonValueKind.String } text => int.TryParse(text.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0,
        { ValueKind: JsonValueKind.True } => 1,
        _ => 0
    };

    public static long? Long(this JsonElement element, string name) => element.Child(name) switch
    {
        null => null,
        { ValueKind: JsonValueKind.Number } number => number.TryGetInt64(out var integer) ? integer : (long)number.GetDouble(),
        _ => 0
    };

    // Le nombre tel qu'écrit dans le fichier, sans passer par un double.
    public static decimal? Decimal(this JsonElement element, string name) => element.Child(name) switch
    {
        null => null,
        { ValueKind: JsonValueKind.Number } number => number.TryGetDecimal(out var value) ? value : (decimal)number.GetDouble(),
        _ => 0m
    };

    public static double? Double(this JsonElement element, string name) => element.Child(name) switch
    {
        null => null,
        { ValueKind: JsonValueKind.Number } number => number.GetDouble(),
        { ValueKind: JsonValueKind.String } text => double.TryParse(text.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0,
        _ => 0
    };

    public static bool? Bool(this JsonElement element, string name) => element.Child(name) switch
    {
        null => null,
        { ValueKind: JsonValueKind.True } => true,
        { ValueKind: JsonValueKind.String } text => string.Equals(text.GetString()?.Trim(), "true", StringComparison.OrdinalIgnoreCase),
        { ValueKind: JsonValueKind.Number } number => number.GetDouble() != 0,
        _ => false
    };

    public static bool BoolOr(this JsonElement element, string name, bool fallback) =>
        element.Bool(name) ?? fallback;
}
