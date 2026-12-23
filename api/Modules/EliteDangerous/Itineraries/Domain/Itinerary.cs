using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

public sealed class Itinerary
{
    public string Name { get; private set; }
    public string Source { get; }
    public string Type { get; }
    public string RouteData { get; }

    private Itinerary(string routeData, string name, string source, string type)
    {
        Name = name;
        Source = source;
        Type = type;
        RouteData = routeData;
    }

    public static Itinerary Create(string routeData, string name, string source, string type)
    {
        if (string.IsNullOrWhiteSpace(routeData)) throw AppException.Validation("ITINERARY_ROUTE_DATA_REQUIRED", "Le fichier de route est obligatoire.");

        if (string.IsNullOrWhiteSpace(name)) throw AppException.Validation("ITINERARY_NAME_REQUIRED", "Le nom de l'itinéraire est obligatoire.");

        if (string.IsNullOrWhiteSpace(source)) throw AppException.Validation("ITINERARY_SOURCE_REQUIRED", "La source de l'import est obligatoire.");

        if (!ItineraryType.IsKnown(type)) throw AppException.Validation("ITINERARY_UNKNOWN_TYPE", $"Le type d'itinéraire « {type} » n'est pas reconnu.");

        return new Itinerary(routeData, name, source, type);
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw AppException.Validation("ITINERARY_NAME_REQUIRED", "Le nom de l'itinéraire est obligatoire.");

        Name = name;
    }
}
