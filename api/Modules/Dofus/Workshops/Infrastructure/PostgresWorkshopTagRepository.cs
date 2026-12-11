using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresWorkshopTagRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IWorkshopTagRepository
{
    // Ordre de la table, comme l'API Java qui ne triait pas.
    public async Task<List<WorkshopTagView>> FindAll(long userId, int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<WorkshopTagView>(new CommandDefinition(
            """
            SELECT id, name, color
            FROM tools_dofus.workshop_tag
            WHERE user_id = @UserId AND game_version_id = @GameVersionId
            ORDER BY ctid
            """,
            new { UserId = userId, GameVersionId = gameVersionId }));
        return rows.ToList();
    }

    public async Task<WorkshopTag?> FindOwned(long userId, long tagId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<WorkshopTagView>(new CommandDefinition(
            "SELECT id, name, color FROM tools_dofus.workshop_tag WHERE id = @TagId AND user_id = @UserId",
            new { TagId = tagId, UserId = userId }));
        return row is null ? null : WorkshopTag.Rehydrate(row.Id, row.Name, row.Color);
    }

    public async Task<bool> ExistsWithName(long userId, int gameVersionId, string? name)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT EXISTS (
                SELECT 1 FROM tools_dofus.workshop_tag
                WHERE user_id = @UserId AND game_version_id = @GameVersionId AND name = @Name)
            """,
            new { UserId = userId, GameVersionId = gameVersionId, Name = name }));
    }

    public async Task<bool> ExistsOtherWithName(long userId, long tagId, string? name)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT EXISTS (
                SELECT 1
                FROM tools_dofus.workshop_tag other
                JOIN tools_dofus.workshop_tag current ON current.id = @TagId AND current.user_id = other.user_id
                WHERE other.user_id = @UserId
                  AND other.game_version_id = current.game_version_id
                  AND other.name = @Name
                  AND other.id <> current.id)
            """,
            new { TagId = tagId, UserId = userId, Name = name }));
    }

    public Task<long> Create(long userId, int gameVersionId, WorkshopTag tag) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop_tag (game_version_id, user_id, name, color)
            VALUES (@GameVersionId, @UserId, @Name, @Color)
            RETURNING id
            """,
            new { GameVersionId = gameVersionId, UserId = userId, tag.Name, tag.Color },
            session.Transaction));

    public Task Update(long userId, WorkshopTag tag) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "UPDATE tools_dofus.workshop_tag SET name = @Name, color = @Color WHERE id = @Id AND user_id = @UserId",
            new { tag.Name, tag.Color, tag.Id, UserId = userId },
            session.Transaction));

    public Task Delete(long userId, long tagId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop_tag WHERE id = @TagId AND user_id = @UserId",
            new { TagId = tagId, UserId = userId },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");
}
