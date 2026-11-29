using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Infrastructure;

public sealed class PostgresPassiveSkillCatalogRepository(NpgsqlDataSource dataSource) : IPassiveSkillCatalogRepository
{
    public async Task<List<PassiveSkillCatalogItemView>> FindAll()
    {
        const string sql = """
            SELECT id AS Id, name AS Name, description AS Description, rank AS Rank, rank_icon_url AS RankIconUrl,
                   is_negative AS Negative, is_world_tree AS WorldTree
            FROM tools_palworld.passive_skill
            ORDER BY is_negative, rank DESC, name
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(sql));

        return rows
            .Select(row => new PassiveSkillCatalogItemView(
                row.Id, row.Name, row.Description, row.Rank, row.RankIconUrl, row.Negative, row.WorldTree))
            .ToList();
    }

    private sealed class Row
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Rank { get; set; }
        public string? RankIconUrl { get; set; }
        public bool Negative { get; set; }
        public bool WorldTree { get; set; }
    }
}
