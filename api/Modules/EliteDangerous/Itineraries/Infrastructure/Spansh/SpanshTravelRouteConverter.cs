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
    // supercharge faux : trajet calculé sans étoiles à neutrons, celles qu'il croise ne servent pas.
    public static ImportedRoute ConvertJumps(JsonElement result, bool supercharge = true)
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
                supercharge && ReadBool(jump, "has_neutron"),
                ReadBool(jump, "must_refuel"),
                TryGet(jump, "is_scoopable", out _) ? ReadBool(jump, "is_scoopable") : null));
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

    private static JsonObject TravelStep(JsonElement source, string name, long jumps, double distance, bool neutron, bool refuel, bool? scoopable = null)
    {
        var step = Step(ReadLong(source, "id64"), name, jumps, distance);
        var travel = new JsonObject { ["neutron"] = neutron, ["refuel"] = refuel };
        // Absent : la source ne le dit pas.
        if (scoopable is not null) travel["scoopable"] = scoopable;
        step["travel"] = travel;
        return step;
    }

    private static ImportedRoute Route(JsonArray steps) =>
        new(ItineraryType.Travel, SpanshJson.Route(ItineraryType.Travel, EndpointParameters(steps), steps));
}
