using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Imports.Infrastructure;

public sealed class PostgresLabelMappingRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : ILabelMappingRepository
{
    public async Task<Dictionary<string, long>> FindByUserIdAndBroker(long userId, string broker)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<(string Label, long InstrumentId)>(new CommandDefinition(
            "SELECT label, instrument_id FROM tools_bourse.label_mapping WHERE user_id = @UserId AND broker = @Broker",
            new { UserId = userId, Broker = broker }));
        return rows.ToDictionary(r => r.Label, r => r.InstrumentId);
    }

    public Task Upsert(long userId, string broker, string label, long instrumentId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_bourse.label_mapping (user_id, broker, label, instrument_id)
            VALUES (@UserId, @Broker, @Label, @InstrumentId)
            ON CONFLICT (user_id, broker, label) DO UPDATE SET instrument_id = EXCLUDED.instrument_id
            """,
            new { UserId = userId, Broker = broker, Label = label, InstrumentId = instrumentId },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");
}
