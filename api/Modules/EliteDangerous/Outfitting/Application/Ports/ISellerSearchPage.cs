using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;

public interface ISellerSearchPage
{
    // Adresse de la page du site qui montre cette recherche déjà remplie. GalaxySourceUnavailableException : site en panne.
    Task<string> Create(IReadOnlyList<SoughtItem> items, GalacticPosition from, bool fleetCarriers, CancellationToken cancellationToken);
}
