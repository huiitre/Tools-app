using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;

public sealed class PostgresSavedSearchRepository(NpgsqlDataSource dataSource) : ISavedSearchRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const string Columns = """
        id AS Id, code AS Code, name AS Name, type AS Type, criteria::text AS Criteria, created_at AS CreatedAt, updated_at AS UpdatedAt
        """;

    public async Task<List<SavedSearchView>> FindAllVisibleBy(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(
            $"""
            SELECT {Columns}
            FROM tools_elite_dangerous.saved_search
            WHERE user_id = @UserId OR user_id IS NULL
            ORDER BY user_id NULLS FIRST, name, id
            """,
            new { UserId = userId });
        return [.. rows.Select(ToView)];
    }

    public Task<SavedSearchView?> Add(SavedSearch search) =>
        QueryOne(
            $"""
            INSERT INTO tools_elite_dangerous.saved_search (user_id, code, name, type, criteria)
            VALUES (@UserId, @Code, @Name, @Type, @Criteria::jsonb)
            ON CONFLICT (code) DO NOTHING
            RETURNING {Columns}
            """,
            new { search.UserId, search.Code, search.Name, search.Type, Criteria = JsonSerializer.Serialize(search.Criteria, Json) });

    public Task<SavedSearchView?> Update(long searchId, SavedSearch search) =>
        QueryOne(
            $"""
            UPDATE tools_elite_dangerous.saved_search
            SET name = @Name, criteria = @Criteria::jsonb, updated_at = now()
            WHERE id = @SearchId AND user_id IS NOT DISTINCT FROM @UserId
            RETURNING {Columns}
            """,
            new { SearchId = searchId, search.UserId, search.Name, Criteria = JsonSerializer.Serialize(search.Criteria, Json) });

    public Task<bool> Delete(long searchId, long userId) =>
        DeleteOne("DELETE FROM tools_elite_dangerous.saved_search WHERE id = @SearchId AND user_id = @UserId", new { SearchId = searchId, UserId = userId });

    public Task<bool> DeleteSystem(long searchId) =>
        DeleteOne("DELETE FROM tools_elite_dangerous.saved_search WHERE id = @SearchId AND user_id IS NULL", new { SearchId = searchId });

    private async Task<SavedSearchView?> QueryOne(string sql, object parameters)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<Row>(sql, parameters);
        return row is null ? null : ToView(row);
    }

    private async Task<bool> DeleteOne(string sql, object parameters)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(sql, parameters) == 1;
    }

    private static SavedSearchView ToView(Row row) => new(row.Id, row.Code, row.Name, row.Type,
        JsonSerializer.Deserialize<BodySearchCriteria>(row.Criteria, Json)!,
        DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc), DateTime.SpecifyKind(row.UpdatedAt, DateTimeKind.Utc));

    private sealed record Row(long Id, string? Code, string Name, string Type, string Criteria, DateTime CreatedAt, DateTime UpdatedAt);
}
