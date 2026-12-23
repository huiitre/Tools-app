using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;

// Reconnaît la page de Spansh dont vient un export d'après sa forme, et confie sa lecture au convertisseur de cette page.
public sealed class SpanshJsonRouteImporter : IRouteImporter
{
    public string Source => "spansh";

    public List<ImportedRoute> Parse(byte[] fileContent, string fileName)
    {
        using var document = ReadDocument(fileContent, fileName);
        var routes = ReadRoutes(document.RootElement, fileName);

        if (routes.Count == 0)
        {
            throw AppException.Validation("ITINERARY_EMPTY_ROUTE", $"Le fichier {fileName} ne contient aucune étape.");
        }

        return routes;
    }

    private static List<ImportedRoute> ReadRoutes(JsonElement root, string fileName)
    {
        if (!SpanshJson.TryGet(root, "result", out var result))
        {
            throw InvalidFormat(fileName);
        }

        // Export de Tools : déjà au format commun.
        var type = SpanshJson.ReadString(root, "type");
        if (ItineraryType.IsKnown(type) && result.ValueKind == JsonValueKind.Array)
        {
            return [new ImportedRoute(type, root.GetRawText())];
        }

        if (SpanshTradeRouteConverter.IsTradeRoute(result)) return SpanshTradeRouteConverter.Convert(result);
        if (SpanshTradeRouteConverter.IsTradeLoops(result)) return SpanshTradeRouteConverter.ConvertLoops(result);
        if (result.ValueKind == JsonValueKind.Array) return SpanshBodyRouteConverter.Convert(root);
        if (SpanshTouristRouteConverter.IsBodySearchRoute(result)) return [SpanshTouristRouteConverter.Convert(root, result)];
        if (SpanshJson.HasList(result, "system_jumps")) return [SpanshTravelRouteConverter.ConvertSystemJumps(result)];

        if (SpanshJson.HasList(result, "jumps"))
        {
            if (IsFleetCarrierRoute(result))
            {
                throw AppException.Validation(
                    "ITINERARY_FLEET_CARRIER_NOT_SUPPORTED",
                    "Les routes de fleet carrier ne sont pas encore prises en charge.");
            }

            return SpanshEngineerRouteConverter.IsEngineerRoute(result)
                ? [SpanshEngineerRouteConverter.Convert(result)]
                : [SpanshTravelRouteConverter.ConvertJumps(result)];
        }

        throw InvalidFormat(fileName);
    }

    private static JsonDocument ReadDocument(byte[] fileContent, string fileName)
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

    // Seul un carrier transporte son carburant de réserve.
    private static bool IsFleetCarrierRoute(JsonElement result) => SpanshJson.TryGet(result, "tritium_stored", out _);

    private static AppException InvalidFormat(string fileName) => AppException.Validation(
        "ITINERARY_INVALID_JSON_FORMAT",
        $"Le fichier {fileName} n'est pas un export Spansh valide.");
}
