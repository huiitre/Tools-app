using Dapper;
using Npgsql;
using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Domain;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Bourse.Savings.Infrastructure;

public sealed class PostgresSavingsRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : ISavingsRepository
{
    public async Task<List<SavingsProduct>> FindAllProducts()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<RateRow>(new CommandDefinition(
            """
            SELECT p.code, p.name, r.effective_from AS EffectiveFrom, r.rate
            FROM tools_bourse.savings_product p
            LEFT JOIN tools_bourse.savings_rate r ON r.product_id = p.id
            ORDER BY p.id, r.effective_from
            """));

        return rows
            .GroupBy(r => (r.Code, r.Name))
            .Select(g => new SavingsProduct(g.Key.Code, g.Key.Name, g
                .Where(r => r.EffectiveFrom is not null)
                .Select(r => new SavingsRate(r.EffectiveFrom!.Value, r.Rate!.Value)).ToList()))
            .ToList();
    }

    public async Task<bool> ProductExists(string code)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM tools_bourse.savings_product WHERE code = @Code)", new { Code = code }));
    }

    public Task UpsertRate(string productCode, SavingsRate rate) =>
        Connection().ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_bourse.savings_rate (product_id, effective_from, rate)
            SELECT id, @EffectiveFrom, @Rate FROM tools_bourse.savings_product WHERE code = @Code
            ON CONFLICT (product_id, effective_from) DO UPDATE SET rate = EXCLUDED.rate
            """,
            new { Code = productCode, rate.EffectiveFrom, rate.Rate },
            session.Transaction));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record RateRow(string Code, string Name, DateOnly? EffectiveFrom, decimal? Rate);
}
