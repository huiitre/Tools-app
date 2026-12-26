using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

// Calcule un trajet saut par saut. Le calcul peut durer plus d'une minute : il se lance, puis se relit jusqu'au résultat.
// Injoignable : GalaxySourceUnavailableException.
public interface ITravelRoutePlanner
{
    // Identifiant du calcul lancé. Null : départ ou arrivée inconnus de la source.
    Task<Guid?> Start(TravelPlan plan, CancellationToken cancellationToken);

    Task<TravelProgress> Read(Guid jobId, CancellationToken cancellationToken);
}

// Travel null une fois le calcul terminé : aucune route possible.
public sealed record TravelProgress(bool Finished, PlannedTravel? Travel);
