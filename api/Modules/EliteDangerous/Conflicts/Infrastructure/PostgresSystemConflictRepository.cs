using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Conflicts.Domain;

namespace Tools.Api.Modules.EliteDangerous.Conflicts.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port ISystemConflictRepository.
public sealed class PostgresSystemConflictRepository(NpgsqlDataSource dataSource) : ISystemConflictRepository
{
    public Task Save(SystemConflicts conflicts) => Execute("""
        INSERT INTO tools_elite_dangerous.system_conflict AS current (system_address, conflicts, observed_at)
        VALUES (@SystemAddress, @Conflicts::jsonb, @ObservedAt)
        ON CONFLICT (system_address) DO UPDATE SET conflicts = EXCLUDED.conflicts, observed_at = EXCLUDED.observed_at
        WHERE current.observed_at < EXCLUDED.observed_at
        """, conflicts);

    public Task SaveIfKnown(SystemConflicts conflicts) => Execute("""
        UPDATE tools_elite_dangerous.system_conflict SET conflicts = @Conflicts::jsonb, observed_at = @ObservedAt
        WHERE system_address = @SystemAddress AND observed_at < @ObservedAt
        """, conflicts);

    private async Task Execute(string sql, SystemConflicts conflicts)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            conflicts.SystemAddress,
            Conflicts = JsonSerializer.Serialize(conflicts.Conflicts),
            conflicts.ObservedAt,
        }));
    }
}
