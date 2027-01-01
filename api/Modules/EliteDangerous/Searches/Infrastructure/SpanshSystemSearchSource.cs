using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;
using static Tools.Api.Modules.EliteDangerous.Searches.Infrastructure.SpanshSearch;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// Spansh : `POST /api/systems/search` → { count, reference, results[] }, 400 si un système est inconnu.
public sealed class SpanshSystemSearchSource(HttpClient httpClient) : ISystemSearchSource
{
    public async Task<SystemSearchResult?> Search(SystemSearchCriteria criteria, GalaxyPosition? originPosition, CancellationToken cancellationToken)
    {
        using var content = JsonContent.Create(ToRequest(criteria, originPosition, DateOnly.FromDateTime(DateTime.UtcNow)));
        using var document = await GalaxyHttp.PostJson(httpClient, "api/systems/search", content, "spansh", cancellationToken);
        return document is null ? null : ToResult(document.RootElement, originPosition);
    }

    public static JsonObject ToRequest(SystemSearchCriteria criteria, GalaxyPosition? originPosition, DateOnly today)
    {
        var filters = Filters(criteria.Radius);
        AddChoices(filters, "allegiance", criteria.Allegiances);
        AddChoices(filters, "controlling_minor_faction_state", criteria.FactionStates);
        AddChoices(filters, "government", criteria.Governments);
        AddChoices(filters, "primary_economy", criteria.Economies);
        AddChoices(filters, "security", criteria.Securities);
        AddRange(filters, "population", criteria.Population);
        // Jour suivant compris : Spansh arrête la dernière date à minuit.
        if (criteria.MaxAgeDays is { } days) AddDates(filters, "updated_at", today.AddDays(-days), today.AddDays(1));
        return Request(filters, criteria.Origin!, criteria.Destination, originPosition);
    }

    // Avec une arrivée, Spansh donne la distance à la ligne droite : celle au départ est recalculée.
    public static SystemSearchResult ToResult(JsonElement root, GalaxyPosition? originPosition)
    {
        var origin = originPosition ?? OriginOf(root);
        var systems = ReadList(root, "results")
            .Select(system => ToSystem(system, origin?.DistanceTo(PositionOf(system, "")) ?? ReadDouble(system, "distance")))
            .OrderBy(system => system.Distance)
            .ToList();
        return new SystemSearchResult((int)ReadLong(root, "count"), systems);
    }

    private static MatchingSystem ToSystem(JsonElement system, double distance) => new(
        ReadLong(system, "id64"),
        ReadString(system, "name"),
        distance,
        ReadOptionalString(system, "allegiance"),
        ReadOptionalString(system, "controlling_minor_faction_state"),
        ReadOptionalString(system, "controlling_minor_faction"),
        ReadOptionalString(system, "government"),
        ReadOptionalString(system, "primary_economy"),
        ReadOptionalString(system, "security"),
        ReadLong(system, "population"),
        ReadBool(system, "needs_permit"),
        ReadDate(system, "updated_at"));
}
