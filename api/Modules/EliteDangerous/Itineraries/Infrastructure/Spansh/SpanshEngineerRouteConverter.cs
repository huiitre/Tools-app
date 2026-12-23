using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Tournée des ingénieurs : à chaque étape, l'ingénieur à voir et ce qu'il doit faire.
public static class SpanshEngineerRouteConverter
{
    public static bool IsEngineerRoute(JsonElement result) =>
        TryGet(result, "engineers", out _) && ReadList(result, "jumps").Any(jump => HasList(jump, "effects"));

    public static ImportedRoute Convert(JsonElement result)
    {
        var steps = new JsonArray();
        foreach (var stop in ReadList(result, "jumps"))
        {
            steps.Add(EngineerStep(stop));
        }

        return new ImportedRoute(
            ItineraryType.Engineers,
            Route(ItineraryType.Engineers, EndpointParameters(steps), steps));
    }

    private static JsonObject EngineerStep(JsonElement stop)
    {
        // Nombre de sauts non donné par Spansh : seule la distance est connue.
        var step = Step(ReadLong(stop, "id64"), ReadString(stop, "system"), 0, ReadDouble(stop, "distance"));

        // Le système de départ n'a pas d'ingénieur.
        var engineer = ReadString(stop, "engineer");
        if (engineer == "") return step;

        var works = new JsonArray();
        foreach (var blueprint in ReadList(stop, "blueprints"))
        {
            works.Add(Work(blueprint, ReadLong(blueprint, "grade")));
        }

        // Un effet expérimental n'a pas de grade.
        foreach (var effect in ReadList(stop, "effects"))
        {
            works.Add(Work(effect, 0));
        }

        step["engineer"] = new JsonObject { ["name"] = engineer, ["works"] = works };
        return step;
    }

    private static JsonObject Work(JsonElement source, long grade) => new()
    {
        ["module"] = ReadString(source, "module_name"),
        ["name"] = ReadString(source, "name"),
        ["grade"] = grade,
    };
}
