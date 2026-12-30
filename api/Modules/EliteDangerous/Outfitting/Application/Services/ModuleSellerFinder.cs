using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;

// Où acheter des modules : les stations qui les vendent tous, à défaut la plus proche pour chacun, sans les arrêts inutiles.
public sealed class ModuleSellerFinder(IModuleSellerSource source, IMemoryCache cache)
{
    private const int CompleteStations = 5;
    private const int SimultaneousSearches = 4;
    private const int MaxPages = 5;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);

    // refresh : redemande à la source sans lire la réponse gardée.
    public async Task<ModuleSellers> Find(IReadOnlyList<SoughtModule> modules, GalacticPosition from, bool refresh, CancellationToken cancellationToken)
    {
        var sought = modules.OrderBy(module => module.Symbol, StringComparer.Ordinal).ToList();
        var cacheKey = ("elite:module-sellers", string.Join(',', sought.Select(module => module.Symbol)), from);
        if (!refresh && cache.TryGetValue(cacheKey, out ModuleSellers? known) && known is not null) return known;

        var stations = (await FindSellers(sought, from, cancellationToken)).Take(CompleteStations).ToList();
        if (stations.Count == 0 && sought.Count > 1) stations = await FindNearestForEach(sought, from, cancellationToken);

        var visits = stations.Select(station => ModuleSeller.Of(station, sought)).ToList();
        var sellers = new ModuleSellers(
            [.. visits.Where(visit => !visits.Any(visit.IsReplacedBy))],
            [.. sought.Where(module => module.Names.Count > 1).Select(module => module.Symbol)]);
        cache.Set(cacheKey, sellers, CacheDuration);
        return sellers;
    }

    private async Task<List<OutfittingStation>> FindNearestForEach(List<SoughtModule> sought, GalacticPosition from, CancellationToken cancellationToken)
    {
        var nearest = new OutfittingStation?[sought.Count];
        var options = new ParallelOptions { MaxDegreeOfParallelism = SimultaneousSearches, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(Enumerable.Range(0, sought.Count), options, async (index, token) =>
            nearest[index] = (await FindSellers([sought[index]], from, token)).FirstOrDefault());
        return [.. ByDistance(nearest.OfType<OutfittingStation>().DistinctBy(station => (station.System, station.Name)))];
    }

    // La source confond les montures d'une arme et les blindages des vaisseaux : seul le symbole prouve que la station vend
    // le bon module. Aucune dans une page : la suivante est lue.
    private async Task<List<OutfittingStation>> FindSellers(IReadOnlyList<SoughtModule> modules, GalacticPosition from, CancellationToken cancellationToken)
    {
        for (var page = 0; page < MaxPages; page++)
        {
            var stations = await source.FindNearest(modules, from, page, cancellationToken);
            if (stations.Count == 0) break;
            var sellers = stations.Where(station => modules.All(module => station.Symbols.Contains(module.Symbol))).ToList();
            if (sellers.Count > 0) return [.. ByDistance(sellers)];
        }
        return [];
    }

    private static IEnumerable<OutfittingStation> ByDistance(IEnumerable<OutfittingStation> stations) =>
        stations.OrderBy(station => station.Distance).ThenBy(station => station.DistanceToArrival);
}
