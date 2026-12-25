using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// Spansh : `POST /api/bodies/search` → { count, reference, results[] }, 400 si un système est inconnu.
public sealed class SpanshBodySearchSource(HttpClient httpClient) : IBodySearchSource
{
    // Le plus que Spansh accepte par page.
    private const int PageSize = 500;
    // Spansh veut toujours deux bornes.
    private const double NoMaximum = 1_000_000_000;

    public async Task<BodySearchResult?> Search(BodySearchCriteria criteria, GalaxyPosition? originPosition, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(criteria, originPosition));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/bodies/search", content, "spansh", cancellationToken);
        return document is null ? null : ToResult(document.RootElement, originPosition);
    }

    // `is_landable` n'est pas filtré : faux sur tous les astres à atmosphère relevés avant Odyssey.
    public static JsonObject ToRequest(BodySearchCriteria criteria, GalaxyPosition? originPosition)
    {
        var filters = new JsonObject { ["distance"] = new JsonObject { ["min"] = 0, ["max"] = criteria.Radius } };
        AddChoices(filters, "subtype", criteria.Subtypes);
        AddChoices(filters, "atmosphere", criteria.Atmospheres);
        AddChoices(filters, "volcanism_type", criteria.VolcanismTypes);
        AddRange(filters, "surface_temperature", criteria.Temperature);
        AddRange(filters, "gravity", criteria.Gravity);
        AddRange(filters, "distance_to_arrival", criteria.DistanceToArrival);
        AddRange(filters, "surface_pressure", criteria.Pressure);
        AddRange(filters, "estimated_mapping_value", new ValueRange(criteria.MinMappingValue, null));
        if (criteria.MinBiologicalSignals > 0)
        {
            filters["signals"] = new JsonArray(new JsonObject
            {
                ["name"] = "Biological",
                ["comparison"] = "<=>",
                ["count"] = new JsonArray(criteria.MinBiologicalSignals.Value, 999),
            });
        }
        if (criteria.UpdatedBefore is { } updatedBefore)
        {
            filters["updated_at"] = Between("2014-01-01", updatedBefore.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        var request = new JsonObject
        {
            ["filters"] = filters,
            ["sort"] = new JsonArray(new JsonObject { ["distance"] = new JsonObject { ["direction"] = "asc" } }),
            ["size"] = PageSize,
            ["page"] = 0,
        };
        if (!string.IsNullOrWhiteSpace(criteria.Destination))
            request["reference_route"] = new JsonObject { ["source"] = criteria.Origin!.Trim(), ["destination"] = criteria.Destination.Trim() };
        else if (originPosition is not null)
            request["reference_coords"] = new JsonObject { ["x"] = originPosition.X, ["y"] = originPosition.Y, ["z"] = originPosition.Z };
        else
            request["reference_system"] = criteria.Origin!.Trim();
        return request;
    }

    // Avec une arrivée, Spansh donne la distance à la ligne droite : celle au départ est recalculée.
    public static BodySearchResult ToResult(JsonElement root, GalaxyPosition? originPosition)
    {
        var bodies = ReadList(root, "results");
        var origin = originPosition ?? OriginOf(root);
        var systems = bodies
            .GroupBy(body => ReadLong(body, "system_id64"))
            .Select(group => new FoundSystem(
                group.Key,
                ReadString(group.First(), "system_name"),
                origin?.DistanceTo(PositionOf(group.First(), "system_")) ?? ReadDouble(group.First(), "distance"),
                [.. group.Select(ToBody).OrderBy(body => body.DistanceToArrival)]))
            .OrderBy(system => system.Distance)
            .ToList();
        return new BodySearchResult((int)ReadLong(root, "count"), bodies.Count, systems);
    }

    // Un système, ou une liste départ puis arrivée.
    private static GalaxyPosition? OriginOf(JsonElement root)
    {
        if (!TryGet(root, "reference", out var reference)) return null;
        if (reference.ValueKind == JsonValueKind.Array && reference.GetArrayLength() > 0) reference = reference[0];
        return reference.ValueKind == JsonValueKind.Object ? PositionOf(reference, "") : null;
    }

    private static GalaxyPosition PositionOf(JsonElement element, string prefix) =>
        new(ReadDouble(element, prefix + "x"), ReadDouble(element, prefix + "y"), ReadDouble(element, prefix + "z"));

    private static FoundBody ToBody(JsonElement body) => new(
        (int)ReadLong(body, "body_id"),
        ReadString(body, "name"),
        ReadString(body, "subtype"),
        ReadOptionalString(body, "atmosphere"),
        ReadOptionalString(body, "volcanism_type"),
        ReadNumber(body, "gravity"),
        ReadNumber(body, "surface_temperature"),
        ReadNumber(body, "surface_pressure"),
        ReadDouble(body, "distance_to_arrival"),
        (int)ReadList(body, "signals").Where(signal => ReadString(signal, "name") == "Biological").Sum(signal => ReadLong(signal, "count")),
        ReadLong(body, "estimated_scan_value"),
        ReadLong(body, "estimated_mapping_value"),
        DateTime.TryParse(ReadString(body, "updated_at"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var updatedAt)
            ? updatedAt
            : null);

    private static double? ReadNumber(JsonElement element, string property) =>
        TryGet(element, property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    private static string? ReadOptionalString(JsonElement element, string property) =>
        ReadString(element, property) is { Length: > 0 } value ? value : null;

    private static void AddChoices(JsonObject filters, string name, List<string> choices)
    {
        if (choices.Count > 0) filters[name] = new JsonObject { ["value"] = new JsonArray([.. choices.Select(choice => JsonValue.Create(choice))]) };
    }

    private static void AddRange(JsonObject filters, string name, ValueRange range)
    {
        if (!range.IsEmpty()) filters[name] = Between(range.Min ?? 0, range.Max ?? NoMaximum);
    }

    private static JsonObject Between(JsonNode min, JsonNode max) => new() { ["comparison"] = "<=>", ["value"] = new JsonArray(min, max) };
}
