using System.Text.Json;
using System.Text.Json.Nodes;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using static Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh.SpanshJson;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Trajets d'un système à un autre : neutron, exact plotter, touristique sans planète et colonisation.
public static class SpanshTravelRouteConverter
{
    // Exact plotter et colonisation : chaque élément est un saut.
    public static ImportedRoute ConvertJumps(JsonElement result)
    {
        var jumps = ReadList(result, "jumps");
        var steps = new JsonArray();

        foreach (var jump in jumps)
        {
            steps.Add(TravelStep(
                jump,
                ReadString(jump, "name"),
                steps.Count == 0 ? 0 : 1,
                ReadDouble(jump, "distance"),
                ReadBool(jump, "has_neutron"),
                ReadBool(jump, "must_refuel")));
        }

        return Route(steps);
    }

    // Le plotter neutron ne détaille chaque saut que dans « every_jump » ; l'itinéraire touristique ne donne que ses étapes.
    public static ImportedRoute ConvertSystemJumps(JsonElement result)
    {
        var steps = new JsonArray();

        if (HasList(result, "every_jump"))
        {
            foreach (var jump in ReadList(result, "every_jump"))
            {
                steps.Add(TravelStep(
                    jump,
                    ReadString(jump, "system"),
                    steps.Count == 0 ? 0 : 1,
                    ReadDouble(jump, "distance_jumped"),
                    ReadBool(jump, "neutron_star"),
                    false));
            }

            return Route(steps);
        }

        foreach (var stop in ReadList(result, "system_jumps"))
        {
            steps.Add(TravelStep(
                stop,
                ReadString(stop, "system"),
                ReadLong(stop, "jumps"),
                Math.Max(ReadDouble(stop, "distance"), ReadDouble(stop, "distance_jumped")),
                ReadBool(stop, "neutron_star"),
                false));
        }

        return Route(steps);
    }

    private static JsonObject TravelStep(JsonElement source, string name, long jumps, double distance, bool neutron, bool refuel)
    {
        var step = Step(ReadLong(source, "id64"), name, jumps, distance);
        step["travel"] = new JsonObject { ["neutron"] = neutron, ["refuel"] = refuel };
        return step;
    }

    private static ImportedRoute Route(JsonArray steps) =>
        new(ItineraryType.Travel, SpanshJson.Route(ItineraryType.Travel, EndpointParameters(steps), steps));
}
