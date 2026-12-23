using System.Data;
using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Common.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

// Adaptateur PostgreSQL/Dapper : un relevé par colonne JSONB, une ligne par vaisseau.
public sealed class PostgresCommanderEngineeringRepository(NpgsqlDataSource dataSource) : ICommanderEngineeringRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const string SelectSql = """
        SELECT e.commander_id AS CommanderId, c.fid AS CommanderFid, c.name AS CommanderName,
               e.materials::text AS Materials, e.ship_locker::text AS ShipLocker, e.cargo::text AS Cargo,
               e.engineers::text AS Engineers
        FROM tools_elite_dangerous.commander_engineering e
        JOIN tools_elite_dangerous.commander c ON c.id = e.commander_id
        """;

    private const string ShipsSql = """
        SELECT commander_id AS CommanderId, ship_id AS ShipId, type AS Type, name AS Name, ident AS Ident,
               modules::text AS Modules, observed_at AS At
        FROM tools_elite_dangerous.commander_ship
        WHERE commander_id = ANY(@CommanderIds)
        ORDER BY ship_id
        """;

    public async Task<List<CommanderEngineering>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = (await connection.QueryAsync<Row>(new CommandDefinition(
            $"{SelectSql} WHERE c.user_id = @UserId ORDER BY e.updated_at DESC", new { UserId = userId }))).ToList();
        var ships = (await connection.QueryAsync<ShipRow>(new CommandDefinition(
            ShipsSql, new { CommanderIds = rows.Select(row => row.CommanderId).ToArray() }))).ToList();
        return rows.Select(row => ToState(row, ships)).ToList();
    }

    public async Task<CommanderEngineering> Update(
        long userId, string commanderFid, string commanderName, Func<CommanderEngineering, CommanderEngineering> change)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var commanderId = await CommanderTable.Save(connection, transaction, userId, commanderFid, commanderName);
        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT INTO tools_elite_dangerous.commander_engineering (commander_id) VALUES (@CommanderId) ON CONFLICT DO NOTHING",
            new { CommanderId = commanderId }, transaction));

        var row = await connection.QuerySingleAsync<Row>(new CommandDefinition(
            $"{SelectSql} WHERE e.commander_id = @CommanderId FOR UPDATE OF e", new { CommanderId = commanderId }, transaction));
        var ships = (await connection.QueryAsync<ShipRow>(new CommandDefinition(
            ShipsSql, new { CommanderIds = new[] { commanderId } }, transaction))).ToList();

        var updated = change(ToState(row, ships));
        await Write(connection, transaction, commanderId, updated);
        await transaction.CommitAsync();
        return updated;
    }

    private static async Task Write(IDbConnection connection, IDbTransaction transaction, long commanderId, CommanderEngineering state)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_elite_dangerous.commander_engineering
            SET materials = @Materials::jsonb, ship_locker = @ShipLocker::jsonb, cargo = @Cargo::jsonb,
                engineers = @Engineers::jsonb, updated_at = now()
            WHERE commander_id = @CommanderId
            """,
            new
            {
                CommanderId = commanderId,
                Materials = ToJson(state.Materials),
                ShipLocker = ToJson(state.ShipLocker),
                Cargo = ToJson(state.Cargo),
                Engineers = ToJson(state.Engineers)
            },
            transaction));

        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_elite_dangerous.commander_ship WHERE commander_id = @CommanderId AND ship_id <> ALL(@ShipIds)",
            new { CommanderId = commanderId, ShipIds = state.Ships.Select(ship => ship.ShipId).ToArray() },
            transaction));

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_elite_dangerous.commander_ship AS t (commander_id, ship_id, type, name, ident, modules, observed_at)
            VALUES (@CommanderId, @ShipId, @Type, @Name, @Ident, @Modules::jsonb, @At)
            ON CONFLICT (commander_id, ship_id) DO UPDATE SET
                type = excluded.type, name = excluded.name, ident = excluded.ident,
                modules = excluded.modules, observed_at = excluded.observed_at
            WHERE (t.type, t.name, t.ident, t.modules, t.observed_at)
                IS DISTINCT FROM (excluded.type, excluded.name, excluded.ident, excluded.modules, excluded.observed_at)
            """,
            state.Ships.Select(ship => new
            {
                CommanderId = commanderId,
                ship.ShipId,
                ship.Type,
                ship.Name,
                ship.Ident,
                Modules = ToJson(ship.Modules),
                ship.At
            }).ToList(),
            transaction));
    }

    private static CommanderEngineering ToState(Row row, List<ShipRow> ships) => new(
        row.CommanderFid,
        row.CommanderName,
        FromJson<MaterialStock>(row.Materials),
        FromJson<ShipLockerStock>(row.ShipLocker),
        FromJson<CargoStock>(row.Cargo),
        FromJson<EngineerStandings>(row.Engineers),
        [.. ships.Where(ship => ship.CommanderId == row.CommanderId).Select(ship => new CommanderShip(
            ship.ShipId, ship.Type, ship.Name, ship.Ident, FromJson<List<ShipModule>>(ship.Modules),
            DateTime.SpecifyKind(ship.At, DateTimeKind.Utc)))]);

    private static string? ToJson<T>(T? value) where T : class => value is null ? null : JsonSerializer.Serialize(value, Json);

    private static T? FromJson<T>(string? json) where T : class => json is null ? null : JsonSerializer.Deserialize<T>(json, Json);

    private sealed record Row(
        long CommanderId, string CommanderFid, string CommanderName,
        string? Materials, string? ShipLocker, string? Cargo, string? Engineers);

    private sealed record ShipRow(long CommanderId, int ShipId, string Type, string? Name, string? Ident, string? Modules, DateTime At);
}
