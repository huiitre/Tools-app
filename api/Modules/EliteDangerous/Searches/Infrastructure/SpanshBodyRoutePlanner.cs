using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

// Spansh, itinéraire touristique : `POST /api/tourist/route` → { job }, puis `GET /api/results/{job}` jusqu'au résultat.
public sealed class SpanshBodyRoutePlanner(HttpClient httpClient) : IBodyRoutePlanner
{
    private const string Name = "spansh";
    private static readonly TimeSpan FirstWait = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(8);
    // Avec l'envoi et le dernier appel, reste sous la minute qu'un serveur web laisse d'ordinaire à une requête.
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(30);

    public async Task<string?> Plan(BodyRoute route, CancellationToken cancellationToken)
    {
        using var content = new FormUrlEncodedContent(ToForm(route));
        using var submitted = await GalaxyHttp.PostJson(httpClient, "api/tourist/route", content, Name, cancellationToken);
        if (submitted is null) return null;

        var job = ReadString(submitted.RootElement, "job");
        if (job.Length == 0) throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire sans identifiant");
        using var finished = await WaitFor(job, cancellationToken);
        return ToRouteData(finished.RootElement.GetProperty("result"), route);
    }

    private static List<KeyValuePair<string, string>> ToForm(BodyRoute route)
    {
        List<KeyValuePair<string, string>> form =
        [
            new("range", route.Range.ToString(CultureInfo.InvariantCulture)),
            new("source", route.Source.Trim()),
            new("loop", "0"),
            .. route.StopsBetween.Select(name => new KeyValuePair<string, string>("destination", name)),
        ];
        if (!string.IsNullOrWhiteSpace(route.Destination)) form.Add(new("final_destination", route.Destination.Trim()));
        return form;
    }

    private async Task<JsonDocument> WaitFor(string job, CancellationToken cancellationToken)
    {
        var started = Stopwatch.StartNew();
        var wait = FirstWait;
        while (started.Elapsed < Budget)
        {
            await Task.Delay(wait, cancellationToken);
            wait = wait * 2 < LongestWait ? wait * 2 : LongestWait;

            var document = await GalaxyHttp.GetJson(httpClient, $"api/results/{Uri.EscapeDataString(job)}", Name, cancellationToken)
                ?? throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire introuvable");
            if (TryGet(document.RootElement, "result", out var result) && HasList(result, "system_jumps")) return document;
            document.Dispose();
        }
        throw new GalaxySourceUnavailableException(Name, "calcul d'itinéraire trop long");
    }

    // Spansh rend l'ordre et les sauts ; les planètes choisies sont replacées dans leur système.
    public static string ToRouteData(JsonElement result, BodyRoute route)
    {
        var chosen = route.Systems.ToDictionary(system => system.Id64);
        var steps = new JsonArray();
        foreach (var jump in ReadList(result, "system_jumps"))
        {
            var id64 = ReadLong(jump, "id64");
            var step = Step(id64, ReadString(jump, "system"), ReadLong(jump, "jumps"), ReadDouble(jump, "distance"));
            // Retiré une fois placé : un système traversé deux fois ne redonne pas ses planètes.
            if (chosen.Remove(id64, out var system)) step["bodies"] = new JsonArray([.. system.Bodies.Select(body => ToBody(id64, body))]);
            steps.Add(step);
        }

        var parameters = EndpointParameters(steps);
        parameters["range"] = route.Range.ToString(CultureInfo.InvariantCulture);
        return Route(route.Type, parameters, steps);
    }

    private static JsonObject ToBody(long systemId64, RouteBody body) => new()
    {
        // Identifiant du jeu : numéro de l'astre au-dessus des 55 bits de son système.
        ["id64"] = ((long)body.BodyId << 55) | systemId64,
        ["name"] = body.Name,
        ["subtype"] = body.Subtype,
        ["distance_to_arrival"] = body.DistanceToArrival,
        ["estimated_scan_value"] = body.ScanValue,
        ["estimated_mapping_value"] = body.MappingValue,
    };
}
