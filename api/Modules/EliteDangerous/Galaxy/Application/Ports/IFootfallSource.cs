using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

// Un astre a-t-il déjà été foulé. Injoignable : GalaxySourceUnavailableException.
public interface IFootfallSource
{
    Task<BodyFootfallView> FindFootfall(long systemId64, int bodyId, CancellationToken cancellationToken);
}
