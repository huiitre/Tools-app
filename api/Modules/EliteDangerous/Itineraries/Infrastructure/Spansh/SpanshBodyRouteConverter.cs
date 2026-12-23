using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Routes de planètes (Road to Riches, terrestres, ammoniac, rocheuses, exobiologie) : déjà au format commun,
// sauf leurs identifiants écrits en texte, que le suivi compare à ceux du jeu.
public static class SpanshBodyRouteConverter
{
    // Aucune route si Spansh n'a trouvé aucune planète.
    public static List<ImportedRoute> Convert(JsonElement root)
    {
        var hasBodies = SpanshJson.ReadList(root, "result").Any(system => SpanshJson.ReadList(system, "bodies").Count > 0);
        if (!hasBodies) return [];

        var route = JsonObject.Create(root)!;
        var hasSpecies = false;

        foreach (var system in root.GetProperty("result").EnumerateArray().Zip(route["result"]!.AsArray()))
        {
            NormalizeId(system.First, system.Second);

            var bodies = SpanshJson.ReadList(system.First, "bodies");
            for (var index = 0; index < bodies.Count; index++)
            {
                NormalizeId(bodies[index], system.Second!["bodies"]![index]);
                hasSpecies = hasSpecies || SpanshJson.ReadList(bodies[index], "landmarks").Count > 0;
            }
        }

        NormalizeParameters(root, route);

        var type = hasSpecies ? ItineraryType.Exobiology : ItineraryType.Exploration;
        route["type"] = type;

        return [new ImportedRoute(type, route.ToJsonString())];
    }

    private static void NormalizeId(JsonElement source, JsonNode? target)
    {
        if (target is JsonObject item) item["id64"] = SpanshJson.ReadLong(source, "id64");
    }

    // Le départ et l'arrivée sont des systèmes complets : seul leur nom est affiché.
    private static void NormalizeParameters(JsonElement root, JsonObject route)
    {
        if (!SpanshJson.TryGet(root, "parameters", out var parameters) || route["parameters"] is not JsonObject target)
        {
            route["parameters"] = new JsonObject();
            return;
        }

        foreach (var name in new[] { "source", "destination" })
        {
            if (SpanshJson.TryGet(parameters, name, out var system) && system.ValueKind == JsonValueKind.Object)
            {
                target[name] = SpanshJson.ReadString(system, "name");
            }
        }
    }
}
