using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

// Base de la galaxie où chercher des astres. Injoignable : GalaxySourceUnavailableException.
public interface IBodySearchSource
{
    // originPosition : coordonnées du départ quand elles sont connues, un système jamais publié en a aussi.
    // Null : départ ou arrivée inconnus de la source.
    Task<BodySearchResult?> Search(BodySearchCriteria criteria, GalaxyPosition? originPosition, CancellationToken cancellationToken);
}
