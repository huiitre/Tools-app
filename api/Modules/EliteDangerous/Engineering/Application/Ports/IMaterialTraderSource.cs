using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

public interface IMaterialTraderSource
{
    // Null : aucun courtier connu pour cette famille. GalaxySourceUnavailableException : source en panne.
    Task<NearestTrader?> FindNearest(string family, GalacticPosition from, CancellationToken cancellationToken);
}
