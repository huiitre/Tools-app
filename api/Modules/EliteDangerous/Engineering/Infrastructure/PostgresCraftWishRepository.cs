using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

public sealed class PostgresCraftWishRepository(NpgsqlDataSource dataSource) : ICraftWishRepository
{
    public async Task<List<CraftWish>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(
            """
            SELECT c.fid AS CommanderFid, w.kind AS Kind, w.target AS Target, w.name AS Name, w.grade AS Grade, w.quantity AS Quantity
            FROM tools_elite_dangerous.engineering_craft_wish w
            JOIN tools_elite_dangerous.commander c ON c.id = w.commander_id
            WHERE c.user_id = @UserId
            ORDER BY w.id
            """,
            new { UserId = userId });
        return [.. rows.Select(row => new CraftWish(row.CommanderFid, row.Kind, row.Target, row.Name, row.Grade, row.Quantity))];
    }

    public async Task<bool> Save(long userId, CraftWish wish)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var commanderId = await connection.QuerySingleOrDefaultAsync<long?>(
            "SELECT id FROM tools_elite_dangerous.commander WHERE user_id = @UserId AND fid = @CommanderFid",
            new { UserId = userId, wish.CommanderFid });
        if (commanderId is null)
        {
            return false;
        }

        await connection.ExecuteAsync(
            wish.Quantity == 0
                ? """
                  DELETE FROM tools_elite_dangerous.engineering_craft_wish
                  WHERE commander_id = @CommanderId AND kind = @Kind AND target = @Target AND name = @Name
                    AND grade IS NOT DISTINCT FROM @Grade
                  """
                : """
                  INSERT INTO tools_elite_dangerous.engineering_craft_wish (commander_id, kind, target, name, grade, quantity)
                  VALUES (@CommanderId, @Kind, @Target, @Name, @Grade, @Quantity)
                  ON CONFLICT ON CONSTRAINT uq_elite_craft_wish DO UPDATE SET quantity = excluded.quantity
                  """,
            new { CommanderId = commanderId, wish.Kind, wish.Target, wish.Name, Grade = (short?)wish.Grade, Quantity = (short)wish.Quantity });
        return true;
    }

    // Classe à propriétés : Dapper y convertit SMALLINT, ce qu'il ne fait pas pour un constructeur.
    private sealed class Row
    {
        public string CommanderFid { get; init; } = "";
        public string Kind { get; init; } = "";
        public string Target { get; init; } = "";
        public string Name { get; init; } = "";
        public int? Grade { get; init; }
        public int Quantity { get; init; }
    }
}
