using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Items.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Objets 1 à 100 ; le compte de capture porte l'identifiant 9000. Lecture : le prix enregistré pour l'utilisateur.
public sealed class InMemoryItemPriceRepository : IItemPriceRepository
{
    public const long CaptureUserId = 9000;
    private readonly Dictionary<(long ItemId, int ServerId, long UserId), long> prices = [];

    public Task<List<ItemPriceView>> FindPrices(IReadOnlyCollection<long> itemIds, long userId, int gameServerId) =>
        Task.FromResult(itemIds.Where(id => id is >= 1 and <= 100).Select(id => new ItemPriceView(
            id, null, prices.GetValueOrDefault((id, gameServerId, userId)), 0, 0, 0, 0, 0, 0, null, null, null)).ToList());

    public Task<int> CountExistingItems(IReadOnlyCollection<long> itemIds) => Task.FromResult(itemIds.Count(id => id is >= 1 and <= 100));

    public Task<long?> FindUserIdByEmail(string email) =>
        Task.FromResult<long?>(email == PriceSources.CaptureAccountEmail ? CaptureUserId : null);

    public Task Save(long itemId, int gameServerId, long userId, long price)
    {
        prices[(itemId, gameServerId, userId)] = price;
        return Task.CompletedTask;
    }

    public long? PriceOf(long itemId, int gameServerId, long userId) =>
        prices.TryGetValue((itemId, gameServerId, userId), out var price) ? price : null;
}
