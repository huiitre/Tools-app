namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;

public sealed record SystemCoordinates(double X, double Y, double Z);

// Coordonnées d'un système. Null si la source ne le connaît pas ou ne répond pas.
public interface ISystemPositionSource
{
    Task<SystemCoordinates?> Find(long systemAddress, CancellationToken cancellationToken);
}
