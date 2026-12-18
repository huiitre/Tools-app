using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Accounts.Infrastructure;

public sealed class PostgresAccountRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IAccountRepository
{
    private const string SelectColumns = """
        SELECT id, broker, kind, label, opened_on AS OpenedOn
        FROM tools_bourse.account
        """;

    public async Task<List<Account>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<AccountRow>(new CommandDefinition(
            $"{SelectColumns} WHERE user_id = @UserId ORDER BY label", new { UserId = userId }));
        return rows.Select(ToDomain).ToList();
    }

    public async Task<Account?> FindByIdAndUserId(long accountId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<AccountRow>(new CommandDefinition(
            $"{SelectColumns} WHERE id = @AccountId AND user_id = @UserId", new { AccountId = accountId, UserId = userId }));
        return row is null ? null : ToDomain(row);
    }

    public Task<long> Create(long userId, Account account) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_bourse.account (user_id, broker, kind, label, opened_on)
            VALUES (@UserId, @Broker, @Kind, @Label, @OpenedOn)
            RETURNING id
            """,
            new { UserId = userId, account.Broker, Kind = account.Kind.ToCode(), account.Label, account.OpenedOn },
            session.Transaction));

    public async Task<bool> Delete(long accountId, long userId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_bourse.account WHERE id = @AccountId AND user_id = @UserId",
            new { AccountId = accountId, UserId = userId },
            session.Transaction)) > 0;

    private static Account ToDomain(AccountRow row) =>
        Account.Rehydrate(row.Id, row.Broker, AccountKinds.Parse(row.Kind), row.Label, row.OpenedOn);

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record AccountRow(long Id, string Broker, string Kind, string Label, DateOnly OpenedOn);
}
