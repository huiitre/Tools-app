using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Infrastructure;

public sealed class PostgresSpanshImportRepository(NpgsqlDataSource dataSource) : ISpanshImportRepository
{
    private const string SelectSql = """
        SELECT import.id AS Id, import.started_at AS StartedAt, users.name AS StartedBy, import.max_age_days AS MaxAgeDays,
               import.status AS Status, import.finished_at AS FinishedAt, import.progress AS Progress,
               import.powerplay_saved AS PowerplaySaved, import.markets_saved AS MarketsSaved, import.skipped AS Skipped
        FROM {0} AS import
        LEFT JOIN tools_core.users ON users.id = import.started_by
        """;

    private static readonly string AddSql = $"""
        WITH added AS (
            INSERT INTO tools_elite_dangerous.spansh_import (started_at, started_by, max_age_days, status)
            VALUES (@StartedAt, @StartedBy, @MaxAgeDays, @Status)
            RETURNING *
        )
        {string.Format(SelectSql, "added")}
        """;

    private static readonly string LatestSql =
        string.Format(SelectSql, "tools_elite_dangerous.spansh_import") + " ORDER BY import.id DESC LIMIT 1";

    public async Task<SpanshImport> Add(DateTime startedAt, long startedBy, int maxAgeDays)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleAsync<Row>(AddSql, new
        {
            StartedAt = startedAt,
            StartedBy = startedBy,
            MaxAgeDays = maxAgeDays,
            Status = SpanshImportStatus.Running.ToString().ToUpperInvariant(),
        });
        return ToImport(row);
    }

    public async Task SaveResult(SpanshImport import)
    {
        const string sql = """
            UPDATE tools_elite_dangerous.spansh_import
            SET status = @Status, finished_at = @FinishedAt, progress = @Progress, powerplay_saved = @PowerplaySaved,
                markets_saved = @MarketsSaved, skipped = @Skipped
            WHERE id = @Id
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        await connection.ExecuteAsync(sql, new
        {
            import.Id,
            Status = import.Status.ToString().ToUpperInvariant(),
            import.FinishedAt,
            import.Progress,
            import.PowerplaySaved,
            import.MarketsSaved,
            import.Skipped,
        });
    }

    public async Task<SpanshImport?> FindLatest()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<Row>(LatestSql);
        return row is null ? null : ToImport(row);
    }

    private static SpanshImport ToImport(Row row) => new(
        row.Id,
        row.StartedAt,
        row.StartedBy,
        row.MaxAgeDays,
        Enum.Parse<SpanshImportStatus>(row.Status, ignoreCase: true),
        row.FinishedAt,
        row.Progress,
        row.PowerplaySaved,
        row.MarketsSaved,
        row.Skipped);

    private sealed class Row
    {
        public long Id { get; init; }
        public DateTime StartedAt { get; init; }
        public string? StartedBy { get; init; }
        public int MaxAgeDays { get; init; }
        public required string Status { get; init; }
        public DateTime? FinishedAt { get; init; }
        public double Progress { get; init; }
        public long PowerplaySaved { get; init; }
        public long MarketsSaved { get; init; }
        public long Skipped { get; init; }
    }
}
