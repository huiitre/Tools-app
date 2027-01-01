using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

// Base de la galaxie où chercher des systèmes. Injoignable : GalaxySourceUnavailableException.
public interface ISystemSearchSource
{
    // originPosition : coordonnées du départ quand elles sont connues, un système jamais publié en a aussi.
    // Null : départ ou arrivée inconnus de la source.
    Task<SystemSearchResult?> Search(SystemSearchCriteria criteria, GalaxyPosition? originPosition, CancellationToken cancellationToken);
}
