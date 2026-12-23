using System.Data;
using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Common.Infrastructure;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port IFleetCarrierRepository. Chaque relevé est une colonne JSONB.
public sealed class PostgresFleetCarrierRepository(NpgsqlDataSource dataSource) : IFleetCarrierRepository
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const string SelectSql = """
        SELECT f.id AS Id, c.user_id AS UserId, c.fid AS CommanderFid, f.carrier_id AS CarrierId, f.callsign AS Callsign, f.name AS Name,
               f.finance::text AS Finance, f.fuel::text AS Fuel, f.status::text AS Status, f.position::text AS Position,
               f.ships::text AS Ships, f.jump::text AS Jump, f.route::text AS Route
        FROM tools_elite_dangerous.fleet_carrier f
        JOIN tools_elite_dangerous.commander c ON c.id = f.commander_id
        """;

    public async Task<List<FleetCarrier>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            $"{SelectSql} WHERE c.user_id = @UserId ORDER BY f.updated_at DESC", new { UserId = userId }));
        return rows.Select(ToCarrier).ToList();
    }

    public async Task<FleetCarrier> FindOrCreate(long userId, string commanderFid, string commanderName, long carrierId)
    {
        const string insertSql = """
            INSERT INTO tools_elite_dangerous.fleet_carrier (commander_id, carrier_id)
            VALUES (@CommanderId, @CarrierId)
            ON CONFLICT ON CONSTRAINT uq_elite_fleet_carrier_commander DO NOTHING
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var commanderId = await CommanderTable.Save(connection, transaction, userId, commanderFid, commanderName);
        await connection.ExecuteAsync(new CommandDefinition(insertSql, new { CommanderId = commanderId, CarrierId = carrierId }, transaction));
        var row = await connection.QuerySingleAsync<Row>(new CommandDefinition(
            $"{SelectSql} WHERE f.commander_id = @CommanderId", new { CommanderId = commanderId }, transaction));
        await transaction.CommitAsync();
        return ToCarrier(row);
    }

    public async Task<FleetCarrier?> Update(long id, long userId, Func<FleetCarrier, FleetCarrier> change)
    {
        const string updateSql = """
            UPDATE tools_elite_dangerous.fleet_carrier
            SET carrier_id = @CarrierId, callsign = @Callsign, name = @Name,
                finance = @Finance::jsonb, fuel = @Fuel::jsonb, status = @Status::jsonb, position = @Position::jsonb,
                ships = @Ships::jsonb, jump = @Jump::jsonb, route = @Route::jsonb,
                updated_at = now()
            WHERE id = @Id
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var current = await FindAndLock(connection, transaction, id, userId);
        if (current is null) return null;

        var updated = change(current);
        await connection.ExecuteAsync(new CommandDefinition(updateSql, new
        {
            Id = id,
            updated.CarrierId,
            updated.Callsign,
            updated.Name,
            Finance = ToJson(updated.Finance),
            Fuel = ToJson(updated.Fuel),
            Status = ToJson(updated.Status),
            Position = ToJson(updated.Position),
            Ships = ToJson(updated.Ships),
            Jump = ToJson(updated.Jump),
            Route = ToJson(updated.Route),
        }, transaction));
        await transaction.CommitAsync();
        return updated;
    }

    public async Task<List<OwnedFleetCarrier>> FindAllWithBalance()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            $"{SelectSql} WHERE f.finance IS NOT NULL AND f.status IS NOT NULL"));
        return rows.Select(row => new OwnedFleetCarrier(row.UserId, ToCarrier(row))).ToList();
    }

    private static async Task<FleetCarrier?> FindAndLock(IDbConnection connection, IDbTransaction transaction, long id, long userId)
    {
        var row = await connection.QueryFirstOrDefaultAsync<Row>(new CommandDefinition(
            $"{SelectSql} WHERE f.id = @Id AND c.user_id = @UserId FOR UPDATE OF f",
            new { Id = id, UserId = userId },
            transaction));
        return row is null ? null : ToCarrier(row);
    }

    private static FleetCarrier ToCarrier(Row row) => new(
        row.Id,
        row.CommanderFid,
        row.CarrierId,
        row.Callsign,
        row.Name,
        FromJson<CarrierFinance>(row.Finance),
        FromJson<CarrierFuel>(row.Fuel),
        FromJson<CarrierStatus>(row.Status),
        FromJson<CarrierPosition>(row.Position),
        FromJson<CarrierShips>(row.Ships),
        FromJson<CarrierJump>(row.Jump),
        FromJson<CarrierRoute>(row.Route));

    private static string? ToJson<T>(T? value) where T : class => value is null ? null : JsonSerializer.Serialize(value, Json);

    private static T? FromJson<T>(string? json) where T : class => json is null ? null : JsonSerializer.Deserialize<T>(json, Json);

    private sealed record Row(
        long Id, long UserId, string CommanderFid, long CarrierId, string? Callsign, string? Name,
        string? Finance, string? Fuel, string? Status, string? Position, string? Ships, string? Jump, string? Route);
}
