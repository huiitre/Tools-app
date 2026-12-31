using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port ISystemPowerplayRepository. Les deux requêtes d'un relevé partent ensemble : PostgreSQL
// les exécute dans une seule transaction.
public sealed class PostgresSystemPowerplayRepository(NpgsqlDataSource dataSource) : ISystemPowerplayRepository
{
    private const string SaveCurrentSql = """
        INSERT INTO tools_elite_dangerous.system_powerplay AS current
            (system_address, name, x, y, z, state, controlling_power, powers, control_progress, reinforcement, undermining,
             conflict_progress, anarchy, observed_at)
        VALUES (@SystemAddress, @Name, @X, @Y, @Z, @State, @ControllingPower, @Powers, @ControlProgress, @Reinforcement, @Undermining,
                @ConflictProgress::jsonb, @Anarchy, @ObservedAt)
        ON CONFLICT (system_address) DO UPDATE
        SET name = EXCLUDED.name, x = EXCLUDED.x, y = EXCLUDED.y, z = EXCLUDED.z, state = EXCLUDED.state,
            controlling_power = EXCLUDED.controlling_power, powers = EXCLUDED.powers, control_progress = EXCLUDED.control_progress,
            reinforcement = EXCLUDED.reinforcement, undermining = EXCLUDED.undermining,
            conflict_progress = EXCLUDED.conflict_progress, anarchy = COALESCE(EXCLUDED.anarchy, current.anarchy),
            observed_at = EXCLUDED.observed_at
        WHERE current.observed_at < EXCLUDED.observed_at;
        """;

    private const string UpdateCurrentSql = """
        UPDATE tools_elite_dangerous.system_powerplay
        SET state = @State, controlling_power = @ControllingPower, powers = @Powers, control_progress = @ControlProgress,
            reinforcement = @Reinforcement, undermining = @Undermining, conflict_progress = @ConflictProgress::jsonb,
            anarchy = COALESCE(@Anarchy, anarchy), observed_at = @ObservedAt
        WHERE system_address = @SystemAddress AND observed_at < @ObservedAt;
        """;

    private const string SaveDailySql = """
        INSERT INTO tools_elite_dangerous.system_powerplay_daily AS daily
            (system_address, day, state, controlling_power, powers, control_progress, reinforcement, undermining,
             conflict_progress, observed_at)
        SELECT system_address, @Day, @State, @ControllingPower, @Powers, @ControlProgress, @Reinforcement, @Undermining,
               @ConflictProgress::jsonb, @ObservedAt
        FROM tools_elite_dangerous.system_powerplay
        WHERE system_address = @SystemAddress
        ON CONFLICT (system_address, day) DO UPDATE
        SET state = EXCLUDED.state, controlling_power = EXCLUDED.controlling_power, powers = EXCLUDED.powers,
            control_progress = EXCLUDED.control_progress, reinforcement = EXCLUDED.reinforcement,
            undermining = EXCLUDED.undermining, conflict_progress = EXCLUDED.conflict_progress, observed_at = EXCLUDED.observed_at
        WHERE daily.observed_at < EXCLUDED.observed_at;
        """;

    public Task<bool> Save(SystemPowerplay powerplay) => Execute(SaveCurrentSql + SaveDailySql, powerplay);

    public Task<bool> SaveIfKnown(SystemPowerplay powerplay) => Execute(UpdateCurrentSql + SaveDailySql, powerplay);

    public async Task<int> DeleteDailyBefore(DateOnly day)
    {
        const string sql = "DELETE FROM tools_elite_dangerous.system_powerplay_daily WHERE day < @Day";

        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(new CommandDefinition(sql, new { Day = day }));
    }

    private async Task<bool> Execute(string sql, SystemPowerplay powerplay)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.ExecuteAsync(new CommandDefinition(sql, new
        {
            powerplay.SystemAddress,
            powerplay.Name,
            powerplay.X,
            powerplay.Y,
            powerplay.Z,
            powerplay.Day,
            powerplay.State,
            powerplay.ControllingPower,
            Powers = powerplay.Powers.ToArray(),
            powerplay.ControlProgress,
            powerplay.Reinforcement,
            powerplay.Undermining,
            ConflictProgress = powerplay.ConflictProgress.Count == 0 ? null : JsonSerializer.Serialize(powerplay.ConflictProgress),
            powerplay.Anarchy,
            powerplay.ObservedAt,
        })) > 0;
    }
}
