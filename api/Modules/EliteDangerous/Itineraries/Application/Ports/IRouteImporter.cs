namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

public interface IRouteImporter
{
    string Source { get; }

    // Un fichier donne une route, ou plusieurs (boucles commerciales).
    List<ImportedRoute> Parse(byte[] fileContent, string fileName);
}

// Une route lue dans un fichier, au format commun suivi par Tools.
public sealed record ImportedRoute(string Type, string RouteData);
