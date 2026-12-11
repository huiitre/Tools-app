using Tools.Api.Modules.Dofus.Almanax.Application.Ports;
using Tools.Api.Modules.Dofus.Almanax.Domain;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.IntegrationTests.Fakes;

// Almanax 1 à 3 existent, sans date ni objet : le calendrier est vide.
public sealed class InMemoryAlmanaxRepositories : IAlmanaxReader, IAlmanaxSubscriptionRepository
{
    private readonly List<(long UserId, long AlmanaxId)> subscriptions = [];

    public Task<List<AlmanaxEntry>> FindAll() => Task.FromResult(new List<AlmanaxEntry>());

    public Task<bool> Exists(long almanaxId) => Task.FromResult(almanaxId is >= 1 and <= 3);

    public Task<Dictionary<long, ItemView>> FindDofus3Items(IReadOnlyCollection<long> itemIds) => Task.FromResult(new Dictionary<long, ItemView>());

    public Task<bool> Exists(long userId, long almanaxId) => Task.FromResult(subscriptions.Contains((userId, almanaxId)));

    public Task Add(long userId, long almanaxId, DateOnly date)
    {
        subscriptions.Add((userId, almanaxId));
        return Task.CompletedTask;
    }

    public Task<int> Remove(long userId, long almanaxId) => Task.FromResult(subscriptions.RemoveAll(s => s == (userId, almanaxId)));

    public Task<List<long>> FindAlmanaxIds(long userId) =>
        Task.FromResult(subscriptions.Where(s => s.UserId == userId).Select(s => s.AlmanaxId).ToList());

    public Task<List<long>> FindUserIds(long almanaxId) =>
        Task.FromResult(subscriptions.Where(s => s.AlmanaxId == almanaxId).Select(s => s.UserId).ToList());
}
