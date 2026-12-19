namespace Tools.Api.Modules.EliteDangerous.Itineraries.Application.Ports;

public interface IRouteImporter
{
    string Source { get; }
    string Parse(byte[] fileContent, string fileName);
}