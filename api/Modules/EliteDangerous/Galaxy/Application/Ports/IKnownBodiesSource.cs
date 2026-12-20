using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

// Une base de la galaxie (Spansh, EDSM). Null : système inconnu de la source ; injoignable : GalaxySourceUnavailableException.
public interface IKnownBodiesSource
{
    string Name { get; }

    Task<KnownSystemView?> FindSystem(long id64, CancellationToken cancellationToken);
}
