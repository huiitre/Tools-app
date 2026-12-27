using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Health.WeightLogs.Application.Ports;
using Tools.Api.Modules.Health.WeightLogs.Domain;

namespace Tools.Api.Modules.Health.WeightLogs.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresWeightLogRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IWeightLogRepository
{
    private const string SelectColumns = """
        SELECT id, weight, logged_at AS LoggedAt, notes, waist_cm AS WaistCm
        FROM tools_health.weight_log
        """;

    public async Task<List<WeightLog>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var rows = await connection.QueryAsync<WeightLogRow>(new CommandDefinition(
            $"{SelectColumns} WHERE user_id = @UserId ORDER BY logged_at DESC",
            new { UserId = userId }));

        return rows.Select(ToDomain).ToList();
    }

    public async Task<WeightLog?> FindByIdAndUserId(long weightLogId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var row = await connection.QuerySingleOrDefaultAsync<WeightLogRow>(new CommandDefinition(
            $"{SelectColumns} WHERE id = @WeightLogId AND user_id = @UserId",
            new { WeightLogId = weightLogId, UserId = userId }));

        return row is null ? null : ToDomain(row);
    }

    // Npgsql n'écrit dans un timestamptz qu'une date en UTC.
    public Task<long> Create(long userId, WeightLog weightLog) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_health.weight_log (user_id, weight, logged_at, notes, waist_cm)
            VALUES (@UserId, @Weight, @LoggedAt, @Notes, @WaistCm)
            RETURNING id
            """,
            new
            {
                UserId = userId,
                weightLog.Weight,
                LoggedAt = weightLog.LogDate.ToUniversalTime(),
                weightLog.Notes,
                weightLog.WaistCm
            },
            session.Transaction));

    public async Task<bool> Update(long userId, WeightLog weightLog) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_health.weight_log
            SET weight = @Weight,
                logged_at = @LoggedAt,
                notes = @Notes,
                waist_cm = @WaistCm,
                updated_at = now()
            WHERE id = @Id AND user_id = @UserId
            """,
            new
            {
                weightLog.Id,
                UserId = userId,
                weightLog.Weight,
                LoggedAt = weightLog.LogDate.ToUniversalTime(),
                weightLog.Notes,
                weightLog.WaistCm
            },
            session.Transaction)) > 0;

    public async Task<bool> Delete(long weightLogId, long userId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_health.weight_log WHERE id = @WeightLogId AND user_id = @UserId",
            new { WeightLogId = weightLogId, UserId = userId },
            session.Transaction)) > 0;

    // Npgsql lit un timestamptz en DateTime UTC.
    private static WeightLog ToDomain(WeightLogRow row) =>
        WeightLog.Rehydrate(
            row.Id,
            row.Weight,
            new DateTimeOffset(DateTime.SpecifyKind(row.LoggedAt, DateTimeKind.Utc)),
            row.Notes,
            row.WaistCm);

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record WeightLogRow(long Id, decimal Weight, DateTime LoggedAt, string? Notes, decimal? WaistCm);
}
