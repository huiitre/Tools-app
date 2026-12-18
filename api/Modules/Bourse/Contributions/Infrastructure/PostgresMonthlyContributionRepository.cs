using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Contributions.Application.Ports;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Contributions.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresMonthlyContributionRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IMonthlyContributionRepository
{
    public async Task<List<StoredMonthlyContribution>> FindByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<StoredMonthlyContribution>(new CommandDefinition(
            """
            SELECT instrument_id AS InstrumentId, encrypted_amount AS EncryptedAmount, encryption_iv AS EncryptionIv
            FROM tools_bourse.monthly_contribution
            WHERE user_id = @UserId
            """,
            new { UserId = userId }));
        return rows.ToList();
    }

    public async Task ReplaceAll(long userId, IReadOnlyList<StoredMonthlyContribution> contributions)
    {
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_bourse.monthly_contribution WHERE user_id = @UserId",
            new { UserId = userId },
            session.Transaction));

        if (contributions.Count == 0) return;

        await Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_bourse.monthly_contribution (user_id, instrument_id, encrypted_amount, encryption_iv)
            SELECT @UserId, i, a, v
            FROM unnest(@InstrumentIds, @Amounts, @Ivs) AS x (i, a, v)
            """,
            new
            {
                UserId = userId,
                InstrumentIds = contributions.Select(c => c.InstrumentId).ToArray(),
                Amounts = contributions.Select(c => c.EncryptedAmount).ToArray(),
                Ivs = contributions.Select(c => c.EncryptionIv).ToArray()
            },
            session.Transaction));
    }

    public async Task DeleteByInstrument(long userId, long instrumentId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_bourse.monthly_contribution WHERE user_id = @UserId AND instrument_id = @InstrumentId",
            new { UserId = userId, InstrumentId = instrumentId },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");
}
