using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresWorkshopRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IWorkshopRepository
{
    public async Task<Workshop?> FindOwned(long userId, long workshopId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<WorkshopRow>(new CommandDefinition(
            """
            SELECT id, name, COALESCE(is_active, false) AS Active, is_pinned AS Pinned
            FROM tools_dofus.workshop
            WHERE id = @WorkshopId AND user_id = @UserId
            """,
            new { WorkshopId = workshopId, UserId = userId }));
        return row is null ? null : Workshop.Rehydrate(row.Id, row.Name, row.Active, row.Pinned);
    }

    public async Task<bool> ExistsWithName(long userId, int gameVersionId, string? name)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT EXISTS (
                SELECT 1 FROM tools_dofus.workshop
                WHERE user_id = @UserId AND game_version_id = @GameVersionId AND name = @Name)
            """,
            new { UserId = userId, GameVersionId = gameVersionId, Name = name }));
    }

    public async Task<bool> ExistsOtherWithName(long userId, long workshopId, string? name)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            """
            SELECT EXISTS (
                SELECT 1
                FROM tools_dofus.workshop other
                JOIN tools_dofus.workshop current ON current.id = @WorkshopId AND current.user_id = other.user_id
                WHERE other.user_id = @UserId
                  AND other.game_version_id = current.game_version_id
                  AND other.name = @Name
                  AND other.id <> current.id)
            """,
            new { WorkshopId = workshopId, UserId = userId, Name = name }));
    }

    public Task<long> Create(long userId, int gameVersionId, Workshop workshop) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop (game_version_id, user_id, name, is_active, is_pinned)
            VALUES (@GameVersionId, @UserId, @Name, @Active, @Pinned)
            RETURNING id
            """,
            new { GameVersionId = gameVersionId, UserId = userId, workshop.Name, workshop.Active, workshop.Pinned },
            session.Transaction));

    public Task Update(long userId, Workshop workshop) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_dofus.workshop
            SET name = @Name, is_active = @Active, is_pinned = @Pinned
            WHERE id = @Id AND user_id = @UserId
            """,
            new { workshop.Name, workshop.Active, workshop.Pinned, workshop.Id, UserId = userId },
            session.Transaction));

    public Task Delete(long userId, long workshopId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop WHERE id = @WorkshopId AND user_id = @UserId",
            new { WorkshopId = workshopId, UserId = userId },
            session.Transaction));

    public Task AddTags(long userId, long workshopId, IReadOnlyCollection<long> tagIds) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop_has_tag (workshop_id, tag_id)
            SELECT w.id, t.id
            FROM tools_dofus.workshop w
            JOIN tools_dofus.workshop_tag t ON t.id = ANY(@TagIds) AND t.user_id = w.user_id
            WHERE w.id = @WorkshopId AND w.user_id = @UserId
            ON CONFLICT DO NOTHING
            """,
            new { WorkshopId = workshopId, UserId = userId, TagIds = tagIds.ToArray() },
            session.Transaction));

    public Task RemoveTag(long userId, long workshopId, long tagId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM tools_dofus.workshop_has_tag wht
            USING tools_dofus.workshop w
            WHERE wht.workshop_id = @WorkshopId AND wht.tag_id = @TagId
              AND w.id = wht.workshop_id AND w.user_id = @UserId
            """,
            new { WorkshopId = workshopId, TagId = tagId, UserId = userId },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record WorkshopRow(long Id, string Name, bool Active, bool Pinned);
}
