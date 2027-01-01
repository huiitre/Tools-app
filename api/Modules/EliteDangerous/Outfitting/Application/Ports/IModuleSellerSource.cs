using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;

// GalaxySourceUnavailableException : source en panne.
public interface IModuleSellerSource
{
    // Stations qui vendent tout ce qui est cherché, la plus proche d'abord, page par page à partir de 0 ; vide après la dernière.
    // Peut rendre une station qui n'a qu'une variante d'un module.
    Task<List<OutfittingStation>> FindNearest(IReadOnlyList<SoughtItem> items, GalacticPosition from, int page, CancellationToken cancellationToken);

    // Systèmes habités où l'on n'entre qu'avec un permis.
    Task<IReadOnlySet<long>> FindPermitSystems(CancellationToken cancellationToken);
}
