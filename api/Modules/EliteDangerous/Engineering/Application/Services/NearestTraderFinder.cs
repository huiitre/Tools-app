using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;

// Courtier le plus proche d'une position : réponse déjà connue si possible, sinon demandée à la source.
public sealed class NearestTraderFinder(IMaterialTraderSource source, IMemoryCache cache, ILogger<NearestTraderFinder> logger)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);

    // Null : aucun courtier connu, ou source en panne (redemandée au prochain appel).
    public async Task<NearestTrader?> Find(string family, GalacticPosition from, CancellationToken cancellationToken)
    {
        var cacheKey = ("elite:nearest-trader", family, from);
        if (cache.TryGetValue(cacheKey, out NearestTrader? known)) return known;

        try
        {
            var trader = await source.FindNearest(family, from, cancellationToken);
            cache.Set(cacheKey, trader, CacheDuration);
            return trader;
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            return null;
        }
    }
}
