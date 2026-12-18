using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Instruments.Infrastructure;

public sealed class PostgresInstrumentPriceRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IInstrumentPriceRepository
{
    public async Task<DateOnly?> FindLastDate(long instrumentId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<DateOnly?>(new CommandDefinition(
            "SELECT max(price_date) FROM tools_bourse.instrument_price WHERE instrument_id = @InstrumentId",
            new { InstrumentId = instrumentId }));
    }

    public async Task<List<DailyPrice>> FindByInstrumentId(long instrumentId) =>
        (await FindByInstrumentIds([instrumentId])).GetValueOrDefault(instrumentId) ?? [];

    public async Task<Dictionary<long, List<DailyPrice>>> FindByInstrumentIds(IReadOnlyCollection<long> instrumentIds)
    {
        if (instrumentIds.Count == 0) return [];

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<PriceRow>(new CommandDefinition(
            """
            SELECT instrument_id AS InstrumentId, price_date AS PriceDate, close
            FROM tools_bourse.instrument_price
            WHERE instrument_id = ANY(@Ids)
            ORDER BY instrument_id, price_date
            """,
            new { Ids = instrumentIds.ToArray() }));

        return rows
            .GroupBy(r => r.InstrumentId)
            .ToDictionary(g => g.Key, g => g.Select(r => new DailyPrice(r.PriceDate, r.Close)).ToList());
    }

    public async Task<Dictionary<long, PriceRange>> FindRanges(IReadOnlyCollection<long> instrumentIds)
    {
        if (instrumentIds.Count == 0) return [];

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<RangeRow>(new CommandDefinition(
            """
            SELECT DISTINCT ON (instrument_id)
                   instrument_id AS InstrumentId,
                   min(price_date) OVER (PARTITION BY instrument_id) AS FirstDate,
                   price_date AS LastDate,
                   close AS LastClose
            FROM tools_bourse.instrument_price
            WHERE instrument_id = ANY(@Ids)
            ORDER BY instrument_id, price_date DESC
            """,
            new { Ids = instrumentIds.ToArray() }));

        return rows.ToDictionary(r => r.InstrumentId, r => new PriceRange(r.FirstDate, r.LastDate, r.LastClose));
    }

    public async Task Upsert(long instrumentId, IReadOnlyList<DailyPrice> prices)
    {
        if (prices.Count == 0) return;

        var connection = session.Connection
            ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_bourse.instrument_price (instrument_id, price_date, close)
            SELECT @InstrumentId, d, c FROM unnest(@Dates, @Closes) AS t (d, c)
            ON CONFLICT (instrument_id, price_date) DO UPDATE SET close = EXCLUDED.close
            """,
            new
            {
                InstrumentId = instrumentId,
                Dates = prices.Select(p => p.Date).ToArray(),
                Closes = prices.Select(p => p.Close).ToArray()
            },
            session.Transaction));
    }

    private sealed record PriceRow(long InstrumentId, DateOnly PriceDate, decimal Close);
    private sealed record RangeRow(long InstrumentId, DateOnly FirstDate, DateOnly LastDate, decimal LastClose);
}
