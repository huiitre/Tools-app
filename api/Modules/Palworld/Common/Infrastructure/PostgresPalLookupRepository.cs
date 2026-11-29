using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.Common.Application.Ports;

namespace Tools.Api.Modules.Palworld.Common.Infrastructure;

public sealed class PostgresPalLookupRepository(NpgsqlDataSource dataSource) : IPalLookupRepository
{
    public async Task<Dictionary<string, long>> FindIdByTribeUpper()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<(long Id, string Tribe)>(
            new CommandDefinition("SELECT id, tribe FROM tools_palworld.pal"));

        // En cas de collision de casse, la première ligne lue gagne.
        var result = new Dictionary<string, long>();
        foreach (var (id, tribe) in rows)
        {
            result.TryAdd(tribe.ToUpperInvariant(), id);
        }

        return result;
    }
}
