using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Infrastructure;

public sealed class PostgresItemCatalogRepository(NpgsqlDataSource dataSource) : IItemCatalogRepository
{
    public async Task<List<ItemCatalogView>> FindAll()
    {
        // `price > 0` : le jeu met 0 pour ce qui ne s'échange pas contre de l'or (déblocages de
        // compétence, reliques…) — 169 objets sur 2 466, tous de ce type.
        const string sql = """
            SELECT i.id AS Id, i.slug AS Slug, i.name AS Name, i.icon_url AS IconUrl, i.category AS Category,
                   i.price AS Price,
                   EXISTS(SELECT 1 FROM tools_palworld.merchant_offer mo WHERE mo.item_id = i.id) AS SoldByMerchant
            FROM tools_palworld.item i
            WHERE i.price > 0
            ORDER BY i.category NULLS LAST, i.name
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(sql));

        return rows
            .Select(row => new ItemCatalogView(row.Id, row.Slug, row.Name, row.IconUrl, row.Category, row.Price, row.SoldByMerchant))
            .ToList();
    }

    private sealed class Row
    {
        public long Id { get; set; }
        public string Slug { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? IconUrl { get; set; }
        public string? Category { get; set; }
        public int? Price { get; set; }
        public bool SoldByMerchant { get; set; }
    }
}
