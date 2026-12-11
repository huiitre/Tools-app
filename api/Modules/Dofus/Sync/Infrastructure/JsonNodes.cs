using System.Globalization;
using System.Text.Json;

namespace Tools.Api.Modules.Dofus.Sync.Infrastructure;

// Lecture tolérante des fichiers du jeu, avec les valeurs par défaut de Jackson qu'utilisait l'API Java :
// champ absent = 0 ou chaîne vide, jamais d'erreur.
public static class JsonNodes
{
    public static JsonElement? Path(this JsonElement? node, string name) =>
        node is { ValueKind: JsonValueKind.Object } element && element.TryGetProperty(name, out var child) ? child : null;

    public static JsonElement? Path(this JsonElement node, string name) => ((JsonElement?)node).Path(name);

    public static long AsLong(this JsonElement? node) => node switch
    {
        { ValueKind: JsonValueKind.Number } number => number.TryGetInt64(out var value) ? value : (long)number.GetDouble(),
        { ValueKind: JsonValueKind.String } text => long.TryParse(text.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0,
        { ValueKind: JsonValueKind.True } => 1,
        _ => 0,
    };

    public static string AsText(this JsonElement? node) => node switch
    {
        { ValueKind: JsonValueKind.String } text => text.GetString() ?? "",
        { ValueKind: JsonValueKind.Number } number => number.GetRawText(),
        { ValueKind: JsonValueKind.True } => "true",
        { ValueKind: JsonValueKind.False } => "false",
        { ValueKind: JsonValueKind.Null } => "null",
        _ => "",
    };

    // Valeurs d'un tableau, ou d'un objet (comme l'itération Jackson) ; rien sinon.
    public static IEnumerable<JsonElement> Elements(this JsonElement? node) => node switch
    {
        { ValueKind: JsonValueKind.Array } array => array.EnumerateArray(),
        { ValueKind: JsonValueKind.Object } obj => obj.EnumerateObject().Select(property => property.Value),
        _ => [],
    };

    public static IEnumerable<JsonProperty> Fields(this JsonElement? node) =>
        node is { ValueKind: JsonValueKind.Object } obj ? obj.EnumerateObject() : [];

    // Entrées « references.RefIds » d'un fichier Dofus 3 dont la classe vaut className (toutes si null).
    public static IEnumerable<JsonElement> RefIds(this JsonDocument document, string? className = null) =>
        ((JsonElement?)document.RootElement).Path("references").Path("RefIds").Elements()
            .Where(reference => className is null || reference.Path("type").Path("class").AsText() == className)
            .Select(reference => reference.Path("data") ?? default);
}
