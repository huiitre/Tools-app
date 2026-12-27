using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure;

// Lecture et suppression : connexion propre. Enregistrement : transaction en cours, avec la wishlist.
public sealed class PostgresShipBuildRepository(NpgsqlDataSource dataSource, PostgresSession session) : IShipBuildRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const string Columns = """
        b.id AS Id, c.fid AS CommanderFid, b.name AS Name, b.ship AS Ship,
        b.source_ship_id AS SourceShipId, b.modules::text AS Modules, b.created_at AS CreatedAt, b.updated_at AS UpdatedAt
        """;

    public async Task<List<ShipBuild>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(
            $"""
            SELECT {Columns}
            FROM tools_elite_dangerous.ship_build b
            JOIN tools_elite_dangerous.commander c ON c.id = b.commander_id
            WHERE c.user_id = @UserId
            ORDER BY b.name, b.id
            """,
            new { UserId = userId });
        return [.. rows.Select(ToBuild)];
    }

    public Task<ShipBuild?> FindById(long userId, long buildId) =>
        QueryOne(
            $"""
            SELECT {Columns}
            FROM tools_elite_dangerous.ship_build b
            JOIN tools_elite_dangerous.commander c ON c.id = b.commander_id
            WHERE b.id = @BuildId AND c.user_id = @UserId
            """,
            new { BuildId = buildId, UserId = userId });

    public Task<ShipBuild?> Add(long userId, NewShipBuild build) =>
        SaveOne(
            $"""
            WITH b AS (
                INSERT INTO tools_elite_dangerous.ship_build (commander_id, name, ship, source_ship_id, modules)
                SELECT id, @Name, @Ship, @SourceShipId, @Modules::jsonb
                FROM tools_elite_dangerous.commander
                WHERE user_id = @UserId AND fid = @CommanderFid
                RETURNING *
            )
            SELECT {Columns} FROM b JOIN tools_elite_dangerous.commander c ON c.id = b.commander_id
            """,
            new
            {
                UserId = userId, build.CommanderFid, build.Name, build.Ship, build.SourceShipId,
                Modules = JsonSerializer.Serialize(build.Modules, Json)
            });

    public Task<ShipBuild?> Update(long userId, long buildId, string name, List<BuildModule> modules) =>
        SaveOne(
            $"""
            UPDATE tools_elite_dangerous.ship_build b
            SET name = @Name, modules = @Modules::jsonb, updated_at = now()
            FROM tools_elite_dangerous.commander c
            WHERE b.id = @BuildId AND c.id = b.commander_id AND c.user_id = @UserId
            RETURNING {Columns}
            """,
            new { BuildId = buildId, UserId = userId, Name = name, Modules = JsonSerializer.Serialize(modules, Json) });

    public async Task<bool> Delete(long userId, long buildId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(
            """
            DELETE FROM tools_elite_dangerous.ship_build b
            USING tools_elite_dangerous.commander c
            WHERE b.id = @BuildId AND c.id = b.commander_id AND c.user_id = @UserId
            """,
            new { BuildId = buildId, UserId = userId }) == 1;
    }

    private async Task<ShipBuild?> QueryOne(string sql, object parameters)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<Row>(sql, parameters);
        return row is null ? null : ToBuild(row);
    }

    private async Task<ShipBuild?> SaveOne(string sql, object parameters)
    {
        var connection = session.Connection ?? throw new InvalidOperationException("Aucune transaction ouverte.");
        var row = await connection.QuerySingleOrDefaultAsync<Row>(sql, parameters, session.Transaction);
        return row is null ? null : ToBuild(row);
    }

    private static ShipBuild ToBuild(Row row) => new(row.Id, row.CommanderFid, row.Name, row.Ship, row.SourceShipId,
        JsonSerializer.Deserialize<List<BuildModule>>(row.Modules, Json) ?? [],
        DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc), DateTime.SpecifyKind(row.UpdatedAt, DateTimeKind.Utc));

    private sealed record Row(
        long Id, string CommanderFid, string Name, string Ship, int? SourceShipId, string Modules, DateTime CreatedAt, DateTime UpdatedAt);
}
