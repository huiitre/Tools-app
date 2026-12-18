using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Instruments.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresInstrumentRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IInstrumentRepository
{
    private const string SelectColumns = "SELECT i.id, i.isin, i.ticker, i.name, i.currency FROM tools_bourse.instrument i";

    public async Task<Instrument?> FindByIsin(string isin)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<InstrumentRow>(new CommandDefinition(
            $"{SelectColumns} WHERE i.isin = @Isin", new { Isin = isin }));
        return row is null ? null : ToDomain(row);
    }

    public async Task<List<Instrument>> FindByIds(IReadOnlyCollection<long> instrumentIds)
    {
        if (instrumentIds.Count == 0) return [];

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<InstrumentRow>(new CommandDefinition(
            $"{SelectColumns} WHERE i.id = ANY(@Ids)", new { Ids = instrumentIds.ToArray() }));
        return rows.Select(ToDomain).ToList();
    }

    public async Task<List<Instrument>> FindFollowedByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<InstrumentRow>(new CommandDefinition(
            $"""
            {SelectColumns}
            JOIN tools_bourse.user_instrument ui ON ui.instrument_id = i.id
            WHERE ui.user_id = @UserId
            ORDER BY i.name
            """,
            new { UserId = userId }));
        return rows.Select(ToDomain).ToList();
    }

    public async Task<List<Instrument>> FindAllInUse()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<InstrumentRow>(new CommandDefinition(
            $"""
            {SelectColumns}
            WHERE EXISTS (SELECT 1 FROM tools_bourse.user_instrument ui WHERE ui.instrument_id = i.id)
               OR EXISTS (SELECT 1 FROM tools_bourse.label_mapping lm WHERE lm.instrument_id = i.id)
            ORDER BY i.id
            """));
        return rows.Select(ToDomain).ToList();
    }

    public Task<long> Create(Instrument instrument) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_bourse.instrument (isin, ticker, name, currency)
            VALUES (@Isin, @Ticker, @Name, @Currency)
            RETURNING id
            """,
            new { instrument.Isin, instrument.Ticker, instrument.Name, instrument.Currency },
            session.Transaction));

    public Task Follow(long userId, long instrumentId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_bourse.user_instrument (user_id, instrument_id)
            VALUES (@UserId, @InstrumentId)
            ON CONFLICT DO NOTHING
            """,
            new { UserId = userId, InstrumentId = instrumentId },
            session.Transaction));

    public async Task<bool> Unfollow(long userId, long instrumentId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_bourse.user_instrument WHERE user_id = @UserId AND instrument_id = @InstrumentId",
            new { UserId = userId, InstrumentId = instrumentId },
            session.Transaction)) > 0;

    private static Instrument ToDomain(InstrumentRow row) =>
        Instrument.Rehydrate(row.Id, row.Isin, row.Ticker, row.Name, row.Currency);

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record InstrumentRow(long Id, string Isin, string Ticker, string Name, string Currency);
}
