using Dapper;
using Npgsql;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Views;

namespace Tools.Api.Modules.Dofus.Game.Infrastructure;

// Référentiel en lecture seule : chaque requête ouvre sa propre connexion.
public sealed class PostgresGameRepository(NpgsqlDataSource dataSource) : IGameRepository
{
    public async Task<List<GameVersionView>> FindAllVersions()
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var versions = await connection.QueryAsync<GameVersionView>(new CommandDefinition(
            "SELECT id AS Id, name AS Name, code AS Code FROM tools_dofus.game_version ORDER BY id"));

        return versions.ToList();
    }

    public async Task<List<GameServerView>> FindServersByVersionId(int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var servers = await connection.QueryAsync<GameServerView>(new CommandDefinition(
            """
            SELECT id AS Id, game_version_id AS GameVersionId, name AS Name, code AS Code
            FROM tools_dofus.game_server
            WHERE game_version_id = @GameVersionId
            ORDER BY id
            """,
            new { GameVersionId = gameVersionId }));

        return servers.ToList();
    }

    public async Task<GameVersionView?> FindVersionByServerId(int gameServerId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<GameVersionView>(new CommandDefinition(
            """
            SELECT gv.id AS Id, gv.name AS Name, gv.code AS Code
            FROM tools_dofus.game_version gv
            JOIN tools_dofus.game_server gs ON gs.game_version_id = gv.id
            WHERE gs.id = @GameServerId
            """,
            new { GameServerId = gameServerId }));
    }

    public async Task<GameVersionView?> FindVersionById(int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<GameVersionView>(new CommandDefinition(
            "SELECT id AS Id, name AS Name, code AS Code FROM tools_dofus.game_version WHERE id = @GameVersionId",
            new { GameVersionId = gameVersionId }));
    }
}
