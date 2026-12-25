namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

// Noms des systèmes connus de la galaxie. Injoignable : GalaxySourceUnavailableException.
public interface ISystemNameSource
{
    Task<List<string>> Find(string start, CancellationToken cancellationToken);
}
