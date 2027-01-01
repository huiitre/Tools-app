using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure;

// Données écrites par la synchro, gardées en mémoire : environ 2 Mo relus à chaque changement de module sinon.
public sealed class PostgresOutfittingCatalogue(NpgsqlDataSource dataSource, IMemoryCache cache) : IOutfittingCatalogue
{
    private const string CacheKey = "elite-outfitting-reference";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public async Task<OutfittingReference> Read()
    {
        if (cache.TryGetValue(CacheKey, out OutfittingReference? known) && known is not null)
        {
            return known;
        }

        await using var connection = await dataSource.OpenConnectionAsync();
        using var results = await connection.QueryMultipleAsync("""
            SELECT kind AS Kind, key AS Key, data::text AS Data FROM tools_elite_dangerous.outfitting_reference;
            SELECT fdev_id AS FdevId, symbol AS Symbol, name_en AS Name, name_fr AS NameFr, mount AS Mount FROM tools_elite_dangerous.ship_module_named;
            """);
        var reference = OutfittingReferenceReader.Read(
            [.. await results.ReadAsync<OutfittingRow>()], [.. await results.ReadAsync<ModuleNameRow>()]);
        // Pas encore publiées : à relire au prochain appel.
        if (reference.Ships.Count > 0)
        {
            cache.Set(CacheKey, reference, CacheDuration);
        }
        return reference;
    }
}
