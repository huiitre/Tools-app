using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Tools.Api.Modules.Dofus.Catalogue.Application.Views;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.IntegrationTests.Fakes;

// Catalogue de 45 objets Dofus 3 ; la dernière requête reçue est gardée pour vérifier la normalisation.
public sealed class InMemoryCatalogueRepository : ICatalogueRepository
{
    private static readonly ItemTypeView Amulet = new(233, 1, 3, "Amulette");

    public CatalogueSearchQuery? LastQuery { get; private set; }

    private static ItemView Item(long id, long? parentItemId = null, long? quantity = null) => new(
        id, $"Objet {id}", null, id == 1, id + 1000, 3, 10, Amulet, [], parentItemId, quantity,
        id == 2
            ? [new FarmZoneView(new AreaView(1, 0, "Amakna"), new SubareaView(5, 1, 5, "Coin des Bouftous"),
                [new MonsterView(43, "Bouftou", [], false)], true)]
            : null);

    public Task<List<ItemView>> Search(CatalogueSearchQuery query, int gameVersionId, string gameVersionCode)
    {
        LastQuery = query;
        return Task.FromResult(Enumerable.Range((query.Page - 1) * query.PageSize + 1, query.PageSize)
            .Where(id => id <= 45 && gameVersionId == 3)
            .Select(id => Item(id))
            .ToList());
    }

    public Task<long> Count(string? q, int gameVersionId) => Task.FromResult(gameVersionId == 3 ? 45L : 0L);

    public Task<List<ItemView>> FindRecipeIngredients(long itemId, string gameVersionCode) =>
        Task.FromResult(itemId == 1 ? new List<ItemView> { Item(2, parentItemId: 1, quantity: 3) } : []);
}
