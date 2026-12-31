using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

public sealed class PostgresEngineeringWishlistRepository(NpgsqlDataSource dataSource, PostgresSession session) : IEngineeringWishlistRepository
{
    private const string Columns = """
        l.id AS Id, c.fid AS CommanderFid, l.ship_id AS ShipId, l.slot AS Slot, l.module AS Module, l.target AS Target,
        l.blueprint AS Blueprint, l.rolls AS Rolls, l.experimental AS Experimental, l.created_at AS CreatedAt, l.build_id AS BuildId,
        l.manual_rolls AS ManualRolls
        """;

    public async Task<List<WishlistLine>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(
            $"""
            SELECT {Columns}
            FROM tools_elite_dangerous.engineering_wishlist_line l
            JOIN tools_elite_dangerous.commander c ON c.id = l.commander_id
            WHERE c.user_id = @UserId
            ORDER BY l.id
            """,
            new { UserId = userId }));
        return [.. rows.Select(ToLine)];
    }

    public async Task<WishlistLine?> Add(long userId, NewWishlistLine line)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<Row>(new CommandDefinition(
            $"""
            WITH inserted AS (
                INSERT INTO tools_elite_dangerous.engineering_wishlist_line
                    (commander_id, ship_id, slot, module, target, blueprint, rolls, manual_rolls, experimental)
                SELECT id, @ShipId, @Slot, @Module, @Target, @Blueprint, @Rolls, @ManualRolls, @Experimental
                FROM tools_elite_dangerous.commander
                WHERE user_id = @UserId AND fid = @CommanderFid
                RETURNING *
            )
            SELECT {Columns}
            FROM inserted l
            JOIN tools_elite_dangerous.commander c ON c.id = l.commander_id
            """,
            new
            {
                UserId = userId, line.CommanderFid, line.ShipId, line.Slot, line.Module, line.Target, line.Blueprint,
                Rolls = ToSmallInts(line.Rolls), line.ManualRolls, line.Experimental
            }));
        return row is null ? null : ToLine(row);
    }

    public async Task ReplaceBuildLines(long userId, long buildId, IReadOnlyList<string> slots, IReadOnlyList<NewWishlistLine> lines)
    {
        var connection = session.Connection ?? throw new InvalidOperationException("Aucune transaction ouverte.");
        await connection.ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM tools_elite_dangerous.engineering_wishlist_line l
            USING tools_elite_dangerous.commander c
            WHERE l.build_id = @BuildId AND l.slot = ANY(@Slots) AND c.id = l.commander_id AND c.user_id = @UserId
            """,
            new { BuildId = buildId, UserId = userId, Slots = slots.ToArray() }, session.Transaction));
        foreach (var line in lines)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO tools_elite_dangerous.engineering_wishlist_line
                    (commander_id, build_id, slot, module, target, blueprint, rolls, experimental)
                SELECT b.commander_id, b.id, @Slot, @Module, @Target, @Blueprint, @Rolls, @Experimental
                FROM tools_elite_dangerous.ship_build b
                JOIN tools_elite_dangerous.commander c ON c.id = b.commander_id
                WHERE b.id = @BuildId AND c.user_id = @UserId
                """,
                new
                {
                    BuildId = buildId, UserId = userId, line.Slot, line.Module, line.Target, line.Blueprint,
                    Rolls = ToSmallInts(line.Rolls), line.Experimental
                },
                session.Transaction));
        }
    }

    public async Task<bool> Update(long userId, WishlistLine line)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_elite_dangerous.engineering_wishlist_line l
            SET blueprint = @Blueprint, rolls = @Rolls, manual_rolls = @ManualRolls, experimental = @Experimental
            FROM tools_elite_dangerous.commander c
            WHERE l.id = @Id AND c.id = l.commander_id AND c.user_id = @UserId
            """,
            new { line.Id, UserId = userId, line.Blueprint, Rolls = ToSmallInts(line.Rolls), line.ManualRolls, line.Experimental })) == 1;
    }

    public async Task<bool> Delete(long userId, long lineId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM tools_elite_dangerous.engineering_wishlist_line l
            USING tools_elite_dangerous.commander c
            WHERE l.id = @Id AND c.id = l.commander_id AND c.user_id = @UserId
            """,
            new { Id = lineId, UserId = userId })) == 1;
    }

    private static short[] ToSmallInts(List<int> rolls) => [.. rolls.Select(count => (short)count)];

    private static WishlistLine ToLine(Row row) => new(row.Id, row.CommanderFid, row.ShipId, row.Slot, row.Module, row.Target,
        row.Blueprint, [.. row.Rolls.Select(rolls => (int)rolls)], row.Experimental, DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc))
        { BuildId = row.BuildId, ManualRolls = row.ManualRolls };

    // Classe à propriétés : Dapper y convertit le tableau SMALLINT[], ce qu'il ne fait pas pour un constructeur.
    private sealed class Row
    {
        public long Id { get; init; }
        public string CommanderFid { get; init; } = "";
        public int? ShipId { get; init; }
        public string? Slot { get; init; }
        public string? Module { get; init; }
        public string Target { get; init; } = "";
        public string? Blueprint { get; init; }
        public short[] Rolls { get; init; } = [];
        public string? Experimental { get; init; }
        public DateTime CreatedAt { get; init; }
        public long? BuildId { get; init; }
        public bool ManualRolls { get; init; }
    }
}
