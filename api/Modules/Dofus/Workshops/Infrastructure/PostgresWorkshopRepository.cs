using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Breeds.Domain;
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

    public async Task<bool> ExistsInVersion(long workshopId, int gameVersionId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM tools_dofus.workshop WHERE id = @WorkshopId AND game_version_id = @GameVersionId)",
            new { WorkshopId = workshopId, GameVersionId = (long)gameVersionId }));
    }

    public async Task<List<WorkshopItemQuantity>> FindItemQuantities(long workshopId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<WorkshopItemQuantity>(new CommandDefinition(
            """
            SELECT item_id AS ItemId, quantity::bigint AS Quantity
            FROM tools_dofus.workshop_item
            WHERE workshop_id = @WorkshopId
            ORDER BY id
            """,
            new { WorkshopId = workshopId }))).ToList();
    }

    public async Task<int> CountLinks(long workshopId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT count(*)::int FROM tools_dofus.workshop_link WHERE workshop_id = @WorkshopId",
            new { WorkshopId = workshopId }));
    }

    public async Task<WorkshopLink?> FindLink(long workshopId, long linkId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<LinkRow>(new CommandDefinition(
            "SELECT id, source, url, label FROM tools_dofus.workshop_link WHERE id = @LinkId AND workshop_id = @WorkshopId",
            new { WorkshopId = workshopId, LinkId = linkId }));
        return row is null ? null : new WorkshopLink(row.Id, Enum.Parse<WorkshopLinkSource>(row.Source), row.Url, row.Label);
    }

    // Heure locale sans fuseau, comme les liens déjà enregistrés : ils sont triés par date de création.
    public Task<long> AddLink(long workshopId, WorkshopLinkSource source, string url, string label) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop_link (workshop_id, source, url, label, created_at)
            VALUES (@WorkshopId, @Source, @Url, @Label, @CreatedAt)
            RETURNING id
            """,
            new
            {
                WorkshopId = workshopId, Source = source.ToString(), Url = url, Label = label,
                CreatedAt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
            },
            session.Transaction));

    public Task UpdateLink(long workshopId, long linkId, string url, string label) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "UPDATE tools_dofus.workshop_link SET url = @Url, label = @Label WHERE id = @LinkId AND workshop_id = @WorkshopId",
            new { WorkshopId = workshopId, LinkId = linkId, Url = url, Label = label },
            session.Transaction));

    public Task<int> DeleteLink(long workshopId, long linkId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop_link WHERE id = @LinkId AND workshop_id = @WorkshopId",
            new { WorkshopId = workshopId, LinkId = linkId },
            session.Transaction));

    public async Task<Dictionary<long, long>> FindBreedAssetIds(int gameVersionId, IReadOnlyCollection<long> breedIds)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<(long Id, long AssetId)>(new CommandDefinition(
            "SELECT id, asset_id FROM tools_dofus.breed WHERE game_version_id = @GameVersionId AND id = ANY(@BreedIds)",
            new { GameVersionId = (long)gameVersionId, BreedIds = breedIds.ToArray() }))).ToDictionary(row => row.Id, row => row.AssetId);
    }

    public async Task AddBreeds(long workshopId, int gameVersionId, IReadOnlyDictionary<long, BreedSex> sexByBreedId)
    {
        foreach (var (breedId, sex) in sexByBreedId)
        {
            await Connection().ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO tools_dofus.workshop_has_breed (workshop_id, breed_id, sex)
                SELECT w.id, b.id, @Sex
                FROM tools_dofus.workshop w
                JOIN tools_dofus.breed b ON b.id = @BreedId AND b.game_version_id = w.game_version_id
                WHERE w.id = @WorkshopId AND w.game_version_id = @GameVersionId
                ON CONFLICT DO NOTHING
                """,
                new { WorkshopId = workshopId, BreedId = breedId, GameVersionId = (long)gameVersionId, Sex = sex.ToString().ToUpperInvariant() },
                session.Transaction));
        }
    }

    public Task RemoveBreed(long workshopId, long breedId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop_has_breed WHERE workshop_id = @WorkshopId AND breed_id = @BreedId",
            new { WorkshopId = workshopId, BreedId = breedId },
            session.Transaction));

    public Task AddJobs(long workshopId, int gameVersionId, IReadOnlyCollection<long> jobIds) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_dofus.workshop_has_job (workshop_id, job_id)
            SELECT w.id, j.id
            FROM tools_dofus.workshop w
            JOIN tools_dofus.job j ON j.id = ANY(@JobIds) AND j.game_version_id = w.game_version_id
            WHERE w.id = @WorkshopId AND w.game_version_id = @GameVersionId
            ON CONFLICT DO NOTHING
            """,
            new { WorkshopId = workshopId, GameVersionId = (long)gameVersionId, JobIds = jobIds.ToArray() },
            session.Transaction));

    public Task RemoveJob(long workshopId, long jobId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.workshop_has_job WHERE workshop_id = @WorkshopId AND job_id = @JobId",
            new { WorkshopId = workshopId, JobId = jobId },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record LinkRow(long Id, string Source, string Url, string Label);

    private sealed record WorkshopRow(long Id, string Name, bool Active, bool Pinned);
}
