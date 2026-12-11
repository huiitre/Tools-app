using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;

namespace Tools.Api.Modules.Dofus.Almanax.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresAlmanaxSubscriptionRepository(NpgsqlDataSource dataSource, PostgresSession session) : IAlmanaxSubscriptionRepository
{
    public async Task<bool> Exists(long userId, long almanaxId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM tools_dofus.almanax_subscription WHERE user_id = @UserId AND almanax_id = @AlmanaxId)",
            new { UserId = userId, AlmanaxId = almanaxId }));
    }

    public Task Add(long userId, long almanaxId, DateOnly date) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "INSERT INTO tools_dofus.almanax_subscription (user_id, almanax_id, date) VALUES (@UserId, @AlmanaxId, @Date)",
            new { UserId = userId, AlmanaxId = almanaxId, Date = date },
            session.Transaction));

    public Task<int> Remove(long userId, long almanaxId) =>
        Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_dofus.almanax_subscription WHERE user_id = @UserId AND almanax_id = @AlmanaxId",
            new { UserId = userId, AlmanaxId = almanaxId },
            session.Transaction));

    // Ordre physique de la table, celui que renvoyait l'API Java.
    public async Task<List<long>> FindAlmanaxIds(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<long>(new CommandDefinition(
            "SELECT almanax_id FROM tools_dofus.almanax_subscription WHERE user_id = @UserId ORDER BY ctid",
            new { UserId = userId }))).ToList();
    }

    public async Task<List<long>> FindUserIds(long almanaxId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return (await connection.QueryAsync<long>(new CommandDefinition(
            "SELECT user_id FROM tools_dofus.almanax_subscription WHERE almanax_id = @AlmanaxId ORDER BY ctid",
            new { AlmanaxId = almanaxId }))).ToList();
    }

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");
}
