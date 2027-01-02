using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;

// Courtiers les plus proches d'une position, dans l'ordre : réponse déjà connue si possible, sinon demandée à la source.
public sealed class NearestTraderFinder(IMaterialTraderSource source, IMemoryCache cache, ILogger<NearestTraderFinder> logger)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromDays(1);

    // Vide : aucun courtier connu, ou source en panne (redemandée au prochain appel).
    public async Task<List<NearestTrader>> Find(string family, GalacticPosition from, CancellationToken cancellationToken)
    {
        var cacheKey = ("elite:nearest-trader", family, from);
        if (cache.TryGetValue(cacheKey, out List<NearestTrader>? known) && known is not null) return known;

        try
        {
            var traders = await source.FindNearest(family, from, cancellationToken);
            cache.Set(cacheKey, traders, CacheDuration);
            return traders;
        }
        catch (GalaxySourceUnavailableException error)
        {
            logger.LogWarning("{Message}", error.Message);
            return [];
        }
    }
}
