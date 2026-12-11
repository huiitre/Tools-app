using Tools.Api.Modules.Dofus.Breeds.Application.Ports;
using Tools.Api.Modules.Dofus.Breeds.Application.Views;
using Tools.Api.Modules.Dofus.Items.Application.Ports;
using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Ports;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;
using Tools.Api.Modules.Dofus.Jobs.Application.Ports;
using Tools.Api.Modules.Dofus.Jobs.Application.Views;

namespace Tools.Api.IntegrationTests.Fakes;

// Référentiels Dofus en mémoire, version 3 seulement : le SQL et les URLs sont vérifiés contre la base de dev.
public sealed class InMemoryDofusReferentialRepositories : IItemTypeRepository, IItemRepository, IBreedRepository, IJobRepository
{
    private static readonly ItemTypeView Amulet = new(233, 1, 3, "Amulette");

    private static readonly List<ItemLightView> Items =
    [
        new(10, "Amulette du Bouftou", 10, 3, 2410, Amulet, [new(1, 10, "X1", 99, "https://cdn/99-64.png")]),
        new(11, "Coiffe du Bouftou", 10, 3, 2411, Amulet, [])
    ];

    public Task<List<ItemTypeView>> FindAllByGameVersionId(int gameVersionId) =>
        Task.FromResult(gameVersionId == 3 ? new List<ItemTypeView> { Amulet } : []);

    public Task<List<ItemLightView>> FindLightByAssetIds(int gameVersionId, IReadOnlyCollection<long> assetIds) =>
        Task.FromResult(Items.Where(item => item.GameVersionId == gameVersionId && assetIds.Contains(item.AssetId)).ToList());

    Task<List<BreedView>> IBreedRepository.FindAllByGameVersionId(int gameVersionId) =>
        Task.FromResult(gameVersionId == 3 ? new List<BreedView> { new(9, "Crâ", "https://cdn/Head_91-64.png") } : []);

    Task<List<JobView>> IJobRepository.FindAllByGameVersionId(int gameVersionId) =>
        Task.FromResult(gameVersionId == 3 ? new List<JobView> { new(7, "Alchimiste", null) } : []);
}
