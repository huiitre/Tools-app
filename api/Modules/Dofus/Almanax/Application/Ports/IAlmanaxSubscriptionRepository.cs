namespace Tools.Api.Modules.Dofus.Almanax.Application.Ports;

// Abonnements d'utilisateurs à un almanax : une notification le jour venu.
public interface IAlmanaxSubscriptionRepository
{
    Task<bool> Exists(long userId, long almanaxId);

    Task Add(long userId, long almanaxId, DateOnly date);

    // Nombre d'abonnements supprimés.
    Task<int> Remove(long userId, long almanaxId);

    Task<List<long>> FindAlmanaxIds(long userId);

    Task<List<long>> FindUserIds(long almanaxId);
}
