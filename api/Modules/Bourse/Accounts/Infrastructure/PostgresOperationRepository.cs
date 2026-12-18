using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Accounts.Infrastructure;

public sealed class PostgresOperationRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IOperationRepository
{
    public async Task<List<StoredOperation>> FindAllByAccountId(long accountId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<OperationRow>(new CommandDefinition(
            """
            SELECT id, instrument_id AS InstrumentId, type, operation_date AS OperationDate,
                   encrypted_amounts AS EncryptedAmounts, encryption_iv AS EncryptionIv
            FROM tools_bourse.operation
            WHERE account_id = @AccountId
            ORDER BY operation_date, id
            """,
            new { AccountId = accountId }));

        return rows
            .Select(r => new StoredOperation(r.Id, r.InstrumentId, OperationTypes.Parse(r.Type), r.OperationDate, r.EncryptedAmounts, r.EncryptionIv))
            .ToList();
    }

    public async Task<HashSet<string>> FindFingerprintsByAccountId(long accountId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var fingerprints = await connection.QueryAsync<string>(new CommandDefinition(
            "SELECT fingerprint FROM tools_bourse.operation WHERE account_id = @AccountId",
            new { AccountId = accountId }));
        return fingerprints.ToHashSet();
    }

    public async Task CreateMany(long accountId, long importId, IReadOnlyList<NewOperation> operations)
    {
        if (operations.Count == 0) return;

        await Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_bourse.operation
                (account_id, import_id, instrument_id, type, operation_date, encrypted_amounts, encryption_iv, fingerprint)
            SELECT @AccountId, @ImportId, i, t, d, a, v, f
            FROM unnest(@InstrumentIds, @Types, @Dates, @Amounts, @Ivs, @Fingerprints) AS x (i, t, d, a, v, f)
            """,
            new
            {
                AccountId = accountId,
                ImportId = importId,
                InstrumentIds = operations.Select(o => o.InstrumentId).ToArray(),
                Types = operations.Select(o => o.Type.ToCode()).ToArray(),
                Dates = operations.Select(o => o.Date).ToArray(),
                Amounts = operations.Select(o => o.EncryptedAmounts).ToArray(),
                Ivs = operations.Select(o => o.EncryptionIv).ToArray(),
                Fingerprints = operations.Select(o => o.Fingerprint).ToArray()
            },
            session.Transaction));
    }

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record OperationRow(long Id, long InstrumentId, string Type, DateOnly OperationDate, string EncryptedAmounts, string EncryptionIv);
}
