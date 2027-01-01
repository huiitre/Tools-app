using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port IStationOfferRepository.
public sealed class PostgresStationOfferRepository(NpgsqlDataSource dataSource) : IStationOfferRepository
{
    private const string StationColumns = """
        station.market_id AS MarketId, station.name AS StationName, station.system_address AS SystemAddress,
        station.system_name AS SystemName, station.x, station.y, station.z, station.type, station.body_name AS BodyName, station.distance_ls AS DistanceLs,
        station.large_pads AS LargePads, item.symbol, item.name_en AS Name, item.name_fr AS NameFr
        """;

    public async Task<List<StationOffer>> FindRareGoods(GalacticPosition from, int limit)
    {
        // Les offres rares d'abord (quelques centaines) : sinon PostgreSQL parcourt toutes les stations, de la plus proche à la plus loin.
        const string sql = $"""
            WITH commodity AS MATERIALIZED (
                SELECT market_id, symbol, buy_price, stock
                FROM tools_elite_dangerous.station_commodity
                WHERE symbol = ANY(ARRAY(SELECT symbol::text FROM tools_elite_dangerous.item WHERE family = 'RARE_COMMODITY')) AND stock > 0
            )
            SELECT {StationColumns}, commodity.buy_price AS Price, commodity.stock AS Quantity, station.market_at AS ObservedAt
            FROM commodity
            JOIN tools_elite_dangerous.item_named AS item ON item.symbol = commodity.symbol
            JOIN tools_elite_dangerous.station ON station.market_id = commodity.market_id
            WHERE station.system_address IS NOT NULL AND {UsableStation.Condition}
            ORDER BY (station.x - @X) ^ 2 + (station.y - @Y) ^ 2 + (station.z - @Z) ^ 2, item.symbol
            LIMIT @Limit
            """;

        return await Query(sql, new { from.X, from.Y, from.Z, Limit = limit });
    }

    public async Task<List<StationOffer>> FindCheapGoodsBuyers(
        IReadOnlyCollection<long> systemAddresses, int maxPrice, DateTime observedAfter, int limitPerSystem)
    {
        const string sql = $"""
            SELECT * FROM (
                SELECT {StationColumns}, commodity.sell_price AS Price, commodity.demand AS Quantity, station.market_at AS ObservedAt,
                       row_number() OVER (PARTITION BY station.system_address ORDER BY commodity.demand DESC, item.symbol) AS rank
                FROM tools_elite_dangerous.station
                JOIN tools_elite_dangerous.station_commodity AS commodity ON commodity.market_id = station.market_id
                JOIN tools_elite_dangerous.item_named AS item ON item.symbol = commodity.symbol
                WHERE station.system_address = ANY(@Systems) AND commodity.sell_price BETWEEN 1 AND @MaxPrice AND commodity.demand > 0
                  AND station.market_at >= @ObservedAfter AND {UsableStation.Condition}
            ) AS offer
            WHERE rank <= @LimitPerSystem
            ORDER BY SystemAddress, rank
            """;

        return await Query(sql, new
        {
            Systems = systemAddresses.ToArray(),
            MaxPrice = maxPrice,
            ObservedAfter = observedAfter,
            LimitPerSystem = limitPerSystem,
        });
    }

    public async Task<List<StationPlace>> FindStations(
        IReadOnlyCollection<long> systemAddresses, StationService service, bool inSpace, int limitPerSystem)
    {
        const string sql = $"""
            SELECT MarketId, StationName, SystemAddress, Type, BodyName, DistanceLs, LargePads FROM (
                SELECT market_id AS MarketId, name AS StationName, system_address AS SystemAddress, type AS Type,
                       body_name AS BodyName, distance_ls AS DistanceLs, large_pads AS LargePads,
                       row_number() OVER (PARTITION BY system_address ORDER BY COALESCE(type, '') = ANY(@GroundTypes), distance_ls NULLS LAST, market_id) AS rank
                FROM tools_elite_dangerous.station
                WHERE system_address = ANY(@Systems) AND services @> ARRAY[@Service] AND {UsableStation.Condition}
                  AND (NOT @InSpace OR COALESCE(type, '') <> ALL(@GroundTypes))
            ) AS place
            WHERE rank <= @LimitPerSystem
            ORDER BY SystemAddress, rank
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var places = await connection.QueryAsync<StationPlace>(new CommandDefinition(sql, new
        {
            Systems = systemAddresses.ToArray(),
            Service = service.ToString(),
            InSpace = inSpace,
            GroundTypes = GroundStation.Types.ToArray(),
            LimitPerSystem = limitPerSystem,
        }));
        return places.AsList();
    }

    private async Task<List<StationOffer>> Query(string sql, object parameters)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(sql, parameters));
        return rows.Select(row => row.ToOffer()).ToList();
    }

    private sealed class Row
    {
        public long MarketId { get; init; }
        public string StationName { get; init; } = "";
        public long SystemAddress { get; init; }
        public string SystemName { get; init; } = "";
        public double X { get; init; }
        public double Y { get; init; }
        public double Z { get; init; }
        public string? Type { get; init; }
        public string? BodyName { get; init; }
        public double? DistanceLs { get; init; }
        public int? LargePads { get; init; }
        public string Symbol { get; init; } = "";
        public string Name { get; init; } = "";
        public string? NameFr { get; init; }
        public int Price { get; init; }
        public int Quantity { get; init; }
        public DateTime ObservedAt { get; init; }

        public StationOffer ToOffer() => new(
            MarketId, StationName, SystemAddress, SystemName, X, Y, Z, Type, BodyName, DistanceLs, LargePads, Symbol, Name, NameFr, Price, Quantity, ObservedAt);
    }
}
