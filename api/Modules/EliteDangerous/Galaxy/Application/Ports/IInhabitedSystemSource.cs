using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

// Source injoignable : GalaxySourceUnavailableException.
public interface IInhabitedSystemSource
{
    Task<InhabitedSystemView?> FindNearest(GalacticPosition from, CancellationToken cancellationToken);
}
