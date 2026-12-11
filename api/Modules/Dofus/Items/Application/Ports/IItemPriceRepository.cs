using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Items.Application.Ports;

// Un prix par objet, serveur et utilisateur : le dernier envoyé remplace le précédent.
public interface IItemPriceRepository
{
    Task<List<ItemPriceView>> FindPrices(IReadOnlyCollection<long> itemIds, long userId, int gameServerId);

    Task<int> CountExistingItems(IReadOnlyCollection<long> itemIds);

    Task<long?> FindUserIdByEmail(string email);

    Task Save(long itemId, int gameServerId, long userId, long price);
}
