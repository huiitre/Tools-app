using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;

// Où acheter des modules et leur vaisseau : les stations qui vendent tout, à défaut la plus proche pour chacun, sans les arrêts inutiles.
// Une station à permis s'ajoute toujours à une station ouverte, sans la remplacer : le commandant n'a peut-être pas le permis.
public sealed class ModuleSellerFinder(IModuleSellerSource source, IMemoryCache cache)
{
    private const int CompleteStations = 5;
    private const int SimultaneousSearches = 4;
    private const int MaxPages = 5;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);

    // refresh : redemande à la source sans lire la réponse gardée.
    public async Task<ModuleSellers> Find(IReadOnlyList<SoughtItem> items, GalacticPosition from, bool refresh, CancellationToken cancellationToken)
    {
        var sought = items.OrderBy(item => item.Symbol, StringComparer.Ordinal).ToList();
        var cacheKey = ("elite:module-sellers", string.Join(',', sought.Select(item => item.Symbol)), from);
        if (!refresh && cache.TryGetValue(cacheKey, out ModuleSellers? known) && known is not null) return known;

        var permits = await ReadPermitSystems(cancellationToken);
        var stations = await FindSellers(sought, from, CompleteStations, permits, cancellationToken);
        if (sought.Count > 1 && stations.All(station => permits.Contains(station.SystemId)))
            stations = [.. ByDistance(stations.Concat(await FindNearestForEach(sought, from, permits, cancellationToken))
                .DistinctBy(station => (station.System, station.Name)))];

        var visits = stations.Select(station => ModuleSeller.Of(station, sought, permits.Contains(station.SystemId))).ToList();
        var sellers = new ModuleSellers(
            [.. visits.Where(visit => !visits.Any(visit.IsReplacedBy))],
            [.. sought.OfType<SoughtModule>().Where(module => module.Names.Count > 1).Select(module => module.Symbol)]);
        cache.Set(cacheKey, sellers, CacheDuration);
        return sellers;
    }

    private async Task<IReadOnlySet<long>> ReadPermitSystems(CancellationToken cancellationToken)
    {
        const string cacheKey = "elite:permit-systems";
        if (cache.TryGetValue(cacheKey, out IReadOnlySet<long>? known) && known is not null) return known;
        var permits = await source.FindPermitSystems(cancellationToken);
        cache.Set(cacheKey, permits, CacheDuration);
        return permits;
    }

    private async Task<List<OutfittingStation>> FindNearestForEach(
        List<SoughtItem> sought, GalacticPosition from, IReadOnlySet<long> permits, CancellationToken cancellationToken)
    {
        var nearest = new List<OutfittingStation>[sought.Count];
        var options = new ParallelOptions { MaxDegreeOfParallelism = SimultaneousSearches, CancellationToken = cancellationToken };
        await Parallel.ForEachAsync(Enumerable.Range(0, sought.Count), options, async (index, token) =>
            nearest[index] = await FindSellers([sought[index]], from, 1, permits, token));
        return [.. nearest.SelectMany(stations => stations)];
    }

    // Les count stations ouvertes les plus proches, et les stations à permis rencontrées avant la dernière d'entre elles.
    // La source confond les montures d'une arme et les blindages des vaisseaux : seul le symbole prouve que la station vend
    // le bon module. Aucune station ouverte dans une page : la suivante est lue.
    private async Task<List<OutfittingStation>> FindSellers(
        IReadOnlyList<SoughtItem> items, GalacticPosition from, int count, IReadOnlySet<long> permits, CancellationToken cancellationToken)
    {
        var sellers = new List<OutfittingStation>();
        for (var page = 0; page < MaxPages && sellers.All(station => permits.Contains(station.SystemId)); page++)
        {
            var stations = await source.FindNearest(items, from, page, cancellationToken);
            if (stations.Count == 0) break;
            sellers.AddRange(stations.Where(station => items.All(item => station.Symbols.Contains(item.Symbol))));
        }

        var sorted = ByDistance(sellers).ToList();
        var open = sorted.Where(station => !permits.Contains(station.SystemId)).Take(count).ToList();
        var closed = sorted.Where(station => permits.Contains(station.SystemId)).Take(count)
            .Where(station => open.Count < count || station.Distance <= open[^1].Distance);
        return [.. ByDistance(open.Concat(closed))];
    }

    private static IEnumerable<OutfittingStation> ByDistance(IEnumerable<OutfittingStation> stations) =>
        stations.OrderBy(station => station.Distance).ThenBy(station => station.DistanceToArrival);
}
