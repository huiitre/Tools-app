using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Spansh;

// Export JSON de la page « Fleet Carrier Router » de Spansh : `result.jumps`, du départ à la destination.
public sealed class SpanshCarrierRouteReader : ICarrierRouteReader
{
    public List<CarrierRouteStep> Read(byte[] fileContent, string fileName)
    {
        using var document = Parse(fileContent, fileName);
        if (!SpanshJson.TryGet(document.RootElement, "result", out var result)
            || !SpanshJson.HasList(result, "jumps")
            || !SpanshJsonRouteImporter.IsFleetCarrierRoute(result))
        {
            throw InvalidFormat(fileName);
        }

        var steps = ReadSteps(result);
        if (steps.Count < 2)
            throw AppException.Validation("FLEET_CARRIER_ROUTE_EMPTY", $"Le fichier {fileName} ne contient aucun saut.");
        if (steps.Exists(step => step.SystemAddress == 0 || step.SystemName == "")) throw InvalidFormat(fileName);

        return steps;
    }

    // Une étape intermédiaire sort deux fois, à l'arrivée puis au départ : une seule est gardée.
    public static List<CarrierRouteStep> ReadSteps(JsonElement result)
    {
        var steps = new List<CarrierRouteStep>();
        foreach (var step in SpanshJson.ReadList(result, "jumps").Select(ToStep))
        {
            if (steps.Count > 0 && steps[^1].SystemAddress == step.SystemAddress)
                steps[^1] = steps[^1] with
                {
                    MustRestock = steps[^1].MustRestock || step.MustRestock,
                    RestockTonnes = Math.Max(steps[^1].RestockTonnes, step.RestockTonnes),
                };
            else steps.Add(step);
        }

        return steps;
    }

    private static CarrierRouteStep ToStep(JsonElement jump) => new(
        SpanshJson.ReadLong(jump, "id64"),
        SpanshJson.ReadString(jump, "name"),
        SpanshJson.ReadDouble(jump, "x"),
        SpanshJson.ReadDouble(jump, "y"),
        SpanshJson.ReadDouble(jump, "z"),
        SpanshJson.ReadDouble(jump, "distance"),
        SpanshJson.ReadBool(jump, "must_restock"),
        (int)Math.Round(SpanshJson.ReadDouble(jump, "restock_amount")),
        SpanshJson.ReadBool(jump, "has_icy_ring"),
        SpanshJson.ReadBool(jump, "is_system_pristine"),
        SpanshJson.ReadBool(jump, "is_desired_destination"));

    private static JsonDocument Parse(byte[] fileContent, string fileName)
    {
        try
        {
            return JsonDocument.Parse(fileContent);
        }
        catch (JsonException)
        {
            throw InvalidFormat(fileName);
        }
    }

    private static AppException InvalidFormat(string fileName) => AppException.Validation(
        "FLEET_CARRIER_ROUTE_INVALID",
        $"Le fichier {fileName} n'est pas un itinéraire de fleet carrier exporté de Spansh.");
}
