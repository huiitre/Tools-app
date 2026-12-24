using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.FrenchNames.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FrenchNames.Domain;

namespace Tools.Api.Modules.EliteDangerous.FrenchNames.Infrastructure;

public sealed class PostgresFrenchNameRepository(NpgsqlDataSource dataSource) : IFrenchNameRepository
{
    public async Task<int> FillMissing(IReadOnlyCollection<FrenchName> names)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(
            """
            WITH seen AS (
                SELECT * FROM unnest(@Symbols, @Names) AS row (symbol, name)
            ), items AS (
                UPDATE tools_elite_dangerous.item i SET name_fr = seen.name
                FROM seen WHERE i.symbol = seen.symbol AND i.name_fr IS NULL
                RETURNING 1
            ), modules AS (
                UPDATE tools_elite_dangerous.ship_module m SET name_fr = seen.name
                FROM seen WHERE m.symbol = seen.symbol AND m.name_fr IS NULL
                RETURNING 1
            )
            SELECT (SELECT count(*) FROM items) + (SELECT count(*) FROM modules)
            """,
            new { Symbols = names.Select(name => name.Symbol).ToArray(), Names = names.Select(name => name.Name).ToArray() });
    }
}
