using System.Text;
using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure;

public sealed class SpanshJsonRouteImporter : IRouteImporter
{
    public string Source => "spansh";

    // Un export Road to Riches est conservé tel quel, un itinéraire touristique est ramené à ce format.
    public string Parse(byte[] fileContent, string fileName)
    {
        using var document = JsonDocument.Parse(fileContent);

        if (document.RootElement.TryGetProperty("result", out var result))
        {
            if (result.ValueKind == JsonValueKind.Array)
            {
                return Encoding.UTF8.GetString(fileContent);
            }

            if (SpanshTouristRouteConverter.IsTouristRoute(result))
            {
                return SpanshTouristRouteConverter.Convert(document.RootElement, result);
            }
        }

        throw AppException.Validation(
            "ITINERARY_INVALID_JSON_FORMAT",
            $"Le fichier {fileName} n'est pas un export Spansh valide.");
    }
}
