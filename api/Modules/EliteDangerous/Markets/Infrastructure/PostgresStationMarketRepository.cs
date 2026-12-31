using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port IStationMarketRepository.
public sealed class PostgresStationMarketRepository(NpgsqlDataSource dataSource) : IStationMarketRepository
{
    public async Task SaveStation(Station station)
    {
        const string sql = """
            INSERT INTO tools_elite_dangerous.station AS current
                (market_id, name, system_name, system_address, x, y, z, type, distance_ls, small_pads, medium_pads, large_pads, services, faction_at_war,
                 details_at)
            VALUES (@MarketId, @Name, @SystemName, @SystemAddress, @X, @Y, @Z, @Type, @DistanceLs, @SmallPads, @MediumPads, @LargePads,
                    @Services, @FactionAtWar, @ObservedAt)
            ON CONFLICT (market_id) DO UPDATE
            SET name = EXCLUDED.name, system_name = EXCLUDED.system_name, system_address = EXCLUDED.system_address,
                x = EXCLUDED.x, y = EXCLUDED.y, z = EXCLUDED.z, type = EXCLUDED.type, distance_ls = EXCLUDED.distance_ls,
                small_pads = EXCLUDED.small_pads, medium_pads = EXCLUDED.medium_pads, large_pads = EXCLUDED.large_pads,
                services = EXCLUDED.services, faction_at_war = EXCLUDED.faction_at_war, details_at = EXCLUDED.details_at
            WHERE current.details_at IS NULL OR current.details_at < EXCLUDED.details_at;

            UPDATE tools_elite_dangerous.station SET body_name = @BodyName
            WHERE market_id = @MarketId AND @BodyName::text IS NOT NULL AND body_name IS DISTINCT FROM @BodyName;
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            station.MarketId,
            station.Name,
            station.SystemName,
            station.SystemAddress,
            station.X,
            station.Y,
            station.Z,
            station.Type,
            station.DistanceLs,
            station.SmallPads,
            station.MediumPads,
            station.LargePads,
            Services = station.Services.Select(service => service.ToString()).ToArray(),
            station.BodyName,
            station.FactionAtWar,
            station.ObservedAt,
        }));
    }

    public async Task<bool> SaveMarket(StationMarket market)
    {
        const string stationSql = """
            INSERT INTO tools_elite_dangerous.station AS current (market_id, name, system_name, services, market_at)
            VALUES (@MarketId, @StationName, @SystemName, ARRAY['Market'], @ObservedAt)
            ON CONFLICT (market_id) DO UPDATE
            SET market_at = EXCLUDED.market_at
            WHERE current.market_at IS NULL OR current.market_at < EXCLUDED.market_at
            """;

        // Une ligne inchangée n'est pas réécrite : la même station est souvent relevée plusieurs fois de suite.
        const string commoditiesSql = """
            DELETE FROM tools_elite_dangerous.station_commodity
            WHERE market_id = @MarketId
              AND (symbol = ANY(@Untraded) OR (@IsComplete AND symbol <> ALL(@Symbols)));

            INSERT INTO tools_elite_dangerous.station_commodity AS current (market_id, symbol, buy_price, sell_price, stock, demand)
            SELECT @MarketId, line.symbol, line.buy_price, line.sell_price, line.stock, line.demand
            FROM unnest(@Symbols, @BuyPrices, @SellPrices, @Stocks, @Demands) AS line (symbol, buy_price, sell_price, stock, demand)
            ON CONFLICT (market_id, symbol) DO UPDATE
            SET buy_price = EXCLUDED.buy_price, sell_price = EXCLUDED.sell_price, stock = EXCLUDED.stock, demand = EXCLUDED.demand
            WHERE (current.buy_price, current.sell_price, current.stock, current.demand)
                  IS DISTINCT FROM (EXCLUDED.buy_price, EXCLUDED.sell_price, EXCLUDED.stock, EXCLUDED.demand);
            """;

        var traded = market.Commodities.Where(commodity => commodity.IsTraded).ToList();

        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var isNewer = await connection.ExecuteAsync(new CommandDefinition(
            stationSql, new { market.MarketId, market.StationName, market.SystemName, market.ObservedAt }, transaction)) > 0;
        if (!isNewer) return false;

        await connection.ExecuteAsync(new CommandDefinition(commoditiesSql, new
        {
            market.MarketId,
            market.IsComplete,
            Untraded = market.Commodities.Where(commodity => !commodity.IsTraded).Select(commodity => commodity.Symbol).ToArray(),
            Symbols = traded.Select(commodity => commodity.Symbol).ToArray(),
            BuyPrices = traded.Select(commodity => commodity.BuyPrice).ToArray(),
            SellPrices = traded.Select(commodity => commodity.SellPrice).ToArray(),
            Stocks = traded.Select(commodity => commodity.Stock).ToArray(),
            Demands = traded.Select(commodity => commodity.Demand).ToArray(),
        }, transaction));
        await transaction.CommitAsync();
        return true;
    }
}
