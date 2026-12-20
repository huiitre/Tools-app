using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

public sealed class Itinerary
{
    public string Name { get; private set; }
    public string Source { get; }
    public string RouteData { get; }

    private Itinerary(string routeData, string name, string source)
    {
        Name = name;
        Source = source;
        RouteData = routeData;
    }

    public static Itinerary Create(string routeData, string name, string source)
    {
        if (string.IsNullOrWhiteSpace(routeData)) throw AppException.Validation("ITINERARY_ROUTE_DATA_REQUIRED", "Le fichier de route est obligatoire.");

        if (string.IsNullOrWhiteSpace(name)) throw AppException.Validation("ITINERARY_NAME_REQUIRED", "Le nom de l'itinéraire est obligatoire.");

        if (string.IsNullOrWhiteSpace(source)) throw AppException.Validation("ITINERARY_SOURCE_REQUIRED", "La source de l'import est obligatoire.");

        return new Itinerary(routeData, name, source);
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw AppException.Validation("ITINERARY_NAME_REQUIRED", "Le nom de l'itinéraire est obligatoire.");

        Name = name;
    }
}