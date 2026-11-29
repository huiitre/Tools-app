using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Infrastructure;

public sealed class PostgresMerchantCatalogRepository(NpgsqlDataSource dataSource) : IMerchantCatalogRepository
{
    public async Task<List<MerchantView>> FindAll()
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var offers = (await connection.QueryAsync<OfferRow>("""
            SELECT mo.merchant_id AS MerchantId, i.id AS ItemId, i.slug AS ItemSlug, i.name AS ItemName,
                   i.icon_url AS ItemIconUrl, i.max_stack_count AS ItemMaxStackCount, mo.price AS Price,
                   mo.quantity_per_purchase AS QuantityPerPurchase, mo.product_type AS ProductType
            FROM tools_palworld.merchant_offer mo
            JOIN tools_palworld.item i ON i.id = mo.item_id
            ORDER BY mo.merchant_id, i.name
            """))
            .GroupBy(row => row.MerchantId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new MerchantOfferView(
                    row.ItemId, row.ItemSlug, row.ItemName, row.ItemIconUrl, row.ItemMaxStackCount,
                    row.Price, row.QuantityPerPurchase, row.ProductType))
                .ToList());

        // La devise se joint par slug : c'est la seule clé que merchants.json donne pour elle.
        var merchants = await connection.QueryAsync<MerchantRow>("""
            SELECT m.id AS Id, m.external_id AS ExternalId, m.code AS Code, m.name AS Name,
                   m.portrait_url AS PortraitUrl, m.restock_minute AS RestockMinute,
                   m.currency_item_id AS CurrencyItemId, i.name AS CurrencyName, i.icon_url AS CurrencyIconUrl
            FROM tools_palworld.merchant m
            LEFT JOIN tools_palworld.item i ON i.slug = m.currency_item_id
            ORDER BY m.name NULLS LAST, m.code
            """);

        return merchants
            .Select(row => new MerchantView(
                row.Id, row.ExternalId, row.Code, row.Name, row.PortraitUrl, row.RestockMinute,
                new ShopCurrencyView(row.CurrencyItemId, row.CurrencyName, row.CurrencyIconUrl),
                offers.GetValueOrDefault(row.Id) ?? []))
            .ToList();
    }

    private sealed class OfferRow
    {
        public long MerchantId { get; set; }
        public long ItemId { get; set; }
        public string ItemSlug { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string? ItemIconUrl { get; set; }
        public int? ItemMaxStackCount { get; set; }
        public int Price { get; set; }
        public int QuantityPerPurchase { get; set; }
        public string ProductType { get; set; } = string.Empty;
    }

    private sealed class MerchantRow
    {
        public long Id { get; set; }
        public string ExternalId { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string? PortraitUrl { get; set; }
        public int? RestockMinute { get; set; }
        public string CurrencyItemId { get; set; } = string.Empty;
        public string? CurrencyName { get; set; }
        public string? CurrencyIconUrl { get; set; }
    }
}
