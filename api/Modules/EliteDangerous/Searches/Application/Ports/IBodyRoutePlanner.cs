using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

// Met les systèmes choisis dans l'ordre le plus court. Injoignable : GalaxySourceUnavailableException.
public interface IBodyRoutePlanner
{
    // Route au format commun des itinéraires. Null : départ ou arrivée inconnus de la source.
    Task<string?> Plan(BodyRoute route, CancellationToken cancellationToken);
}
