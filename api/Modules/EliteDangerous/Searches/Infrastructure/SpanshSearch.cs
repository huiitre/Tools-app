using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// Ce que les recherches de Spansh (`/api/<sujet>/search`) ont en commun : filtres, point de départ, lecture des positions.
public static class SpanshSearch
{
    // Le plus que Spansh accepte par page.
    private const int PageSize = 500;
    // Spansh veut toujours deux bornes. Aucune population n'atteint ce maximum.
    private const double NoMaximum = 1_000_000_000_000;

    public static JsonObject Filters(double radius) => new() { ["distance"] = new JsonObject { ["min"] = 0, ["max"] = radius } };

    public static JsonObject Request(JsonObject filters, string origin, string? destination, GalaxyPosition? originPosition)
    {
        var request = new JsonObject
        {
            ["filters"] = filters,
            ["sort"] = new JsonArray(new JsonObject { ["distance"] = new JsonObject { ["direction"] = "asc" } }),
            ["size"] = PageSize,
            ["page"] = 0,
        };
        if (!string.IsNullOrWhiteSpace(destination))
            request["reference_route"] = new JsonObject { ["source"] = origin.Trim(), ["destination"] = destination.Trim() };
        else if (originPosition is not null)
            request["reference_coords"] = new JsonObject { ["x"] = originPosition.X, ["y"] = originPosition.Y, ["z"] = originPosition.Z };
        else
            request["reference_system"] = origin.Trim();
        return request;
    }

    public static void AddChoices(JsonObject filters, string name, List<string> choices)
    {
        if (choices.Count > 0) filters[name] = new JsonObject { ["value"] = new JsonArray([.. choices.Select(choice => JsonValue.Create(choice))]) };
    }

    public static void AddRange(JsonObject filters, string name, ValueRange range)
    {
        if (!range.IsEmpty()) filters[name] = Between(range.Min ?? 0, range.Max ?? NoMaximum);
    }

    public static void AddDates(JsonObject filters, string name, DateOnly from, DateOnly to) =>
        filters[name] = Between(from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    // Départ : un système, ou une liste départ puis arrivée.
    public static GalaxyPosition? OriginOf(JsonElement root)
    {
        if (!TryGet(root, "reference", out var reference)) return null;
        if (reference.ValueKind == JsonValueKind.Array && reference.GetArrayLength() > 0) reference = reference[0];
        return reference.ValueKind == JsonValueKind.Object ? PositionOf(reference, "") : null;
    }

    public static GalaxyPosition PositionOf(JsonElement element, string prefix) =>
        new(ReadDouble(element, prefix + "x"), ReadDouble(element, prefix + "y"), ReadDouble(element, prefix + "z"));

    public static string? ReadOptionalString(JsonElement element, string property) =>
        ReadString(element, property) is { Length: > 0 } value ? value : null;

    public static DateTime? ReadDate(JsonElement element, string property) =>
        DateTime.TryParse(ReadString(element, property), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var date)
            ? date
            : null;

    private static JsonObject Between(JsonNode min, JsonNode max) => new() { ["comparison"] = "<=>", ["value"] = new JsonArray(min, max) };
}
