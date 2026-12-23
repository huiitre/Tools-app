using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;

// Lit un fichier d'itinéraire de fleet carrier.
public interface ICarrierRouteReader
{
    List<CarrierRouteStep> Read(byte[] fileContent, string fileName);
}
