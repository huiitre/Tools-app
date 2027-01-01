using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;
using static Tools.Api.Modules.EliteDangerous.Searches.Infrastructure.SpanshSearch;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// Spansh : `POST /api/bodies/search` → { count, reference, results[] }, 400 si un système est inconnu.
public sealed class SpanshBodySearchSource(HttpClient httpClient) : IBodySearchSource
{
    public async Task<BodySearchResult?> Search(BodySearchCriteria criteria, GalaxyPosition? originPosition, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(criteria, originPosition));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/bodies/search", content, "spansh", cancellationToken);
        return document is null ? null : ToResult(document.RootElement, originPosition);
    }

    // `is_landable` n'est pas filtré : faux sur tous les astres à atmosphère relevés avant Odyssey.
    public static JsonObject ToRequest(BodySearchCriteria criteria, GalaxyPosition? originPosition)
    {
        var filters = Filters(criteria.Radius);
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
        if (criteria.UpdatedBefore is { } updatedBefore) AddDates(filters, "updated_at", new DateOnly(2014, 1, 1), updatedBefore);
        return Request(filters, criteria.Origin!, criteria.Destination, originPosition);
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
        ReadDate(body, "updated_at"));

    private static double? ReadNumber(JsonElement element, string property) =>
        TryGet(element, property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
}
