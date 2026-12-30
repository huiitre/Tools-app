using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;

public interface IModuleSellerSource
{
    // Stations qui vendent ces modules, la plus proche d'abord, page par page à partir de 0 ; vide après la dernière.
    // Peut rendre une station qui n'a qu'une variante d'un module. GalaxySourceUnavailableException : source en panne.
    Task<List<OutfittingStation>> FindNearest(IReadOnlyList<SoughtModule> modules, GalacticPosition from, int page, CancellationToken cancellationToken);
}
