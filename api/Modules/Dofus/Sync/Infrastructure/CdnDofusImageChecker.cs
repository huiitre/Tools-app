using System.Collections.Concurrent;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;

namespace Tools.Api.Modules.Dofus.Sync.Infrastructure;

// Vérifie la présence des images sur le CDN, plusieurs requêtes à la fois (~10 000 pour les monstres).
public sealed class CdnDofusImageChecker(DofusAssetsReader assetsReader) : IDofusImageChecker
{
    private const int Parallelism = 16;

    // Retro : une seule image vectorielle, qui vaut pour les deux résolutions.
    public Task<Dictionary<long, ImageAvailability>> ItemImages(IReadOnlyCollection<long> iconIds, string gameVersionCode) =>
        gameVersionCode == "retro"
            ? Availability(iconIds, iconId => $"retro/img/items/{iconId}.svg", iconId => $"retro/img/items/{iconId}.svg")
            : Availability(iconIds, iconId => $"dofus3/img/item/1x/{iconId}-64.png", iconId => $"dofus3/img/item/2x/{iconId}-128.png");

    public Task<Dictionary<long, ImageAvailability>> MonsterImages(IReadOnlyCollection<long> iconIds) =>
        Availability(iconIds, iconId => $"dofus3/img/monster/1x/{iconId}-64.png", iconId => $"dofus3/img/monster/2x/{iconId}-128.png");

    public async Task<HashSet<long>> ExistingBreedHeads(IReadOnlyCollection<long> iconIds)
    {
        var existing = await ExistingPaths(iconIds.Select(HeadPath));
        return iconIds.Where(iconId => existing.Contains(HeadPath(iconId))).ToHashSet();
    }

    private static string HeadPath(long iconId) => $"dofus3/img/class_head/2x/Head_{iconId}-64.png";

    private async Task<Dictionary<long, ImageAvailability>> Availability(IReadOnlyCollection<long> iconIds, Func<long, string> x1Path, Func<long, string> x2Path)
    {
        var existing = await ExistingPaths(iconIds.SelectMany(iconId => new[] { x1Path(iconId), x2Path(iconId) }));
        return iconIds.ToDictionary(iconId => iconId, iconId => new ImageAvailability(existing.Contains(x1Path(iconId)), existing.Contains(x2Path(iconId))));
    }

    private async Task<HashSet<string>> ExistingPaths(IEnumerable<string> paths)
    {
        var existing = new ConcurrentBag<string>();
        await Parallel.ForEachAsync(paths.Distinct(), new ParallelOptions { MaxDegreeOfParallelism = Parallelism }, async (path, _) =>
        {
            if (await assetsReader.Exists(path)) existing.Add(path);
        });
        return existing.ToHashSet();
    }
}
