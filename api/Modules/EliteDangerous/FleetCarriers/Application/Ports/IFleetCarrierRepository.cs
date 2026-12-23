using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;

public interface IFleetCarrierRepository
{
    Task<List<FleetCarrier>> FindAllByUserId(long userId);

    // Carrier du commandant, créé vide s'il est vu pour la première fois (le commandant aussi).
    Task<FleetCarrier> FindOrCreate(long userId, string commanderFid, string commanderName, long carrierId);

    // Relit le carrier, applique le changement et l'enregistre sans qu'un autre envoi puisse s'intercaler.
    // Null si le carrier n'existe pas ou n'est pas à cet utilisateur.
    Task<FleetCarrier?> Update(long id, long userId, Func<FleetCarrier, FleetCarrier> change);

    // Carriers dont la banque et les services sont connus, tous utilisateurs confondus (tâche de fond).
    Task<List<OwnedFleetCarrier>> FindAllWithBalance();
}

public sealed record OwnedFleetCarrier(long UserId, FleetCarrier Carrier);
