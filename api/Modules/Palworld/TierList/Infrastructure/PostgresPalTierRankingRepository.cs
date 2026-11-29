using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Palworld.TierList.Application.Data;
using Tools.Api.Modules.Palworld.TierList.Application.Ports;

namespace Tools.Api.Modules.Palworld.TierList.Infrastructure;

public sealed class PostgresPalTierRankingRepository(NpgsqlDataSource dataSource, PostgresSession session)
    : IPalTierRankingRepository
{
    public async Task ReplaceAll(IReadOnlyList<PalTierRankingRecord> rows)
    {
        var connection = session.Connection
            ?? throw new InvalidOperationException("Le remplacement du classement exige une transaction ouverte.");

        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_palworld.pal_tier_ranking", transaction: session.Transaction));

        if (rows.Count == 0) return;

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_palworld.pal_tier_ranking (pal_id, category, source, tier)
            SELECT * FROM unnest(@PalIds, @Categories, @Sources, @Tiers)
            """,
            new
            {
                PalIds = rows.Select(row => row.PalId).ToArray(),
                Categories = rows.Select(row => row.Category).ToArray(),
                Sources = rows.Select(row => row.Source).ToArray(),
                Tiers = rows.Select(row => row.Tier).ToArray()
            },
            session.Transaction));
    }

    public async Task<List<PalTierRankingRecord>> FindAll()
    {
        const string sql = """
            SELECT pal_id AS PalId, category AS Category, source AS Source, tier AS Tier
            FROM tools_palworld.pal_tier_ranking
            ORDER BY source, category
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(sql));

        return rows.Select(row => new PalTierRankingRecord(row.PalId, row.Category, row.Source, row.Tier)).ToList();
    }

    private sealed class Row
    {
        public long PalId { get; set; }
        public string Category { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public string Tier { get; set; } = string.Empty;
    }
}
