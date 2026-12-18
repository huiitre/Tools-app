using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Imports.Infrastructure;

public sealed class PostgresImportRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IImportRepository
{
    public async Task<List<ImportRecord>> FindAllByAccountId(long accountId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<ImportRow>(new CommandDefinition(
            """
            SELECT id, imported_at AS ImportedAt, period_from AS PeriodFrom, period_to AS PeriodTo,
                   lines_read AS LinesRead, lines_added AS LinesAdded
            FROM tools_bourse.import
            WHERE account_id = @AccountId
            ORDER BY imported_at DESC
            """,
            new { AccountId = accountId }));

        // Npgsql lit un timestamptz en DateTime UTC.
        return rows
            .Select(r => new ImportRecord(r.Id, new DateTimeOffset(DateTime.SpecifyKind(r.ImportedAt, DateTimeKind.Utc)),
                r.PeriodFrom, r.PeriodTo, r.LinesRead, r.LinesAdded))
            .ToList();
    }

    public Task<long> Create(long accountId, DateOnly periodFrom, DateOnly periodTo, int linesRead, int linesAdded) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_bourse.import (account_id, period_from, period_to, lines_read, lines_added)
            VALUES (@AccountId, @PeriodFrom, @PeriodTo, @LinesRead, @LinesAdded)
            RETURNING id
            """,
            new { AccountId = accountId, PeriodFrom = periodFrom, PeriodTo = periodTo, LinesRead = linesRead, LinesAdded = linesAdded },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record ImportRow(long Id, DateTime ImportedAt, DateOnly PeriodFrom, DateOnly PeriodTo, int LinesRead, int LinesAdded);
}
