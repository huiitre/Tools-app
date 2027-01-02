using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

public interface IMaterialTraderSource
{
    // Les courtiers les plus proches, dans l'ordre ; vide si aucun n'est connu pour cette famille. GalaxySourceUnavailableException : source en panne.
    Task<List<NearestTrader>> FindNearest(string family, GalacticPosition from, CancellationToken cancellationToken);
}
