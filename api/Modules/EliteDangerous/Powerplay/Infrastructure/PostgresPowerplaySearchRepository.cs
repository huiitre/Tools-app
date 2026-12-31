using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;

// Adaptateur PostgreSQL/Dapper du port IPowerplaySearchRepository.
public sealed class PostgresPowerplaySearchRepository(NpgsqlDataSource dataSource) : IPowerplaySearchRepository
{
    private const string SystemColumns = """
        system_address AS SystemAddress, name, x, y, z, observed_at AS ObservedAt, state,
        controlling_power AS ControllingPower, powers, control_progress AS ControlProgress, reinforcement, undermining,
        conflict_progress::text AS ConflictProgress, anarchy
        """;

    public async Task<GalacticPosition?> FindPosition(string systemName)
    {
        const string sql = """
            SELECT x, y, z FROM tools_elite_dangerous.system_powerplay WHERE replace(lower(name), ' ', '') = @Name
            UNION ALL
            SELECT x, y, z FROM tools_elite_dangerous.station WHERE replace(lower(system_name), ' ', '') = @Name AND x IS NOT NULL
            LIMIT 1
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        return await connection.QueryFirstOrDefaultAsync<GalacticPosition>(new CommandDefinition(sql, new { Name = Normalize(systemName) }));
    }

    public async Task<SystemPowerplay?> FindByName(string systemName)
    {
        const string sql = $"""
            SELECT {SystemColumns} FROM tools_elite_dangerous.system_powerplay WHERE replace(lower(name), ' ', '') = @Name LIMIT 1
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QueryFirstOrDefaultAsync<Row>(new CommandDefinition(sql, new { Name = Normalize(systemName) }));
        return row?.ToSystem();
    }

    public async Task<OriginSystem?> FindOrigin(PowerplaySearch search, GalacticPosition position)
    {
        // Les coordonnées du jeu vont de 1/32 en 1/32 d'année-lumière.
        const string systemSql = $"""
            SELECT {SystemColumns} FROM tools_elite_dangerous.system_powerplay
            WHERE x BETWEEN @X - 0.01 AND @X + 0.01 AND y BETWEEN @Y - 0.01 AND @Y + 0.01 AND z BETWEEN @Z - 0.01 AND @Z + 0.01
            LIMIT 1
            """;
        const string stationSql = $"""
            SELECT name, {UsableStation.Condition} AS IsUsable,
                   type IN ('SpaceConstructionDepot', 'PlanetaryConstructionDepot') AS IsConstruction
            FROM tools_elite_dangerous.station
            WHERE system_address = @SystemAddress AND services @> ARRAY[@Service]
              AND (NOT @InSpace OR COALESCE(type, '') <> ALL(@GroundTypes))
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var row = await connection.QueryFirstOrDefaultAsync<Row>(new CommandDefinition(systemSql, new { position.X, position.Y, position.Z }));
        if (row is null) return null;
        if (search.Service is not { } service) return new OriginSystem(row.ToSystem(), false, null);

        var stations = (await connection.QueryAsync<StationRow>(new CommandDefinition(stationSql, new
        {
            row.SystemAddress,
            Service = service.ToString(),
            search.InSpace,
            GroundTypes = GroundStation.Types.ToArray(),
        }))).ToList();
        return new OriginSystem(
            row.ToSystem(),
            stations.Any(station => station.IsUsable),
            stations.FirstOrDefault(station => !station.IsUsable && station.IsConstruction != true)?.Name);
    }

    public async Task<List<SystemPowerplay>> FindNearest(PowerplaySearch search, GalacticPosition from, int limit)
    {
        // Pour un système inoccupé, le jeu liste les Puissances qui peuvent l'acquérir.
        var condition = search.Objective switch
        {
            PowerplayObjective.Acquisition => "state = 'Unoccupied' AND powers @> ARRAY[@Power]",
            PowerplayObjective.Reinforcement => "controlling_power = @Power AND state = ANY(@States)",
            PowerplayObjective.Undermining => "controlling_power <> @Power AND state = ANY(@States)",
            _ => throw new ArgumentOutOfRangeException(nameof(search)),
        };
        if (search.AvoidAnarchy) condition += " AND anarchy IS NOT TRUE";
        if (search.Service is not null)
        {
            condition += $"""
                 AND EXISTS (
                    SELECT 1 FROM tools_elite_dangerous.station
                    WHERE station.system_address = system_powerplay.system_address AND station.services @> ARRAY[@Service]
                      AND {UsableStation.Condition}
                      AND (NOT @InSpace OR COALESCE(station.type, '') <> ALL(@GroundTypes)))
                """;
        }
        var sql = $"""
            SELECT {SystemColumns}
            FROM tools_elite_dangerous.system_powerplay
            WHERE {condition}
            ORDER BY (x - @X) * (x - @X) + (y - @Y) * (y - @Y) + (z - @Z) * (z - @Z)
            LIMIT @Limit
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<Row>(new CommandDefinition(sql, new
        {
            search.Power,
            Service = search.Service?.ToString(),
            search.InSpace,
            GroundTypes = GroundStation.Types.ToArray(),
            States = search.AcceptedStates.ToArray(),
            from.X,
            from.Y,
            from.Z,
            Limit = limit,
        }));
        return rows.Select(row => row.ToSystem()).ToList();
    }

    // « hip68036 » trouve « HIP 68036 ».
    private static string Normalize(string systemName) => systemName.ToLowerInvariant().Replace(" ", "");

    private sealed class StationRow
    {
        public string Name { get; init; } = "";
        public bool IsUsable { get; init; }
        public bool? IsConstruction { get; init; }
    }

    private sealed class Row
    {
        public long SystemAddress { get; init; }
        public string Name { get; init; } = "";
        public double X { get; init; }
        public double Y { get; init; }
        public double Z { get; init; }
        public DateTime ObservedAt { get; init; }
        public string? State { get; init; }
        public string? ControllingPower { get; init; }
        public string[] Powers { get; init; } = [];
        public double? ControlProgress { get; init; }
        public long? Reinforcement { get; init; }
        public long? Undermining { get; init; }
        public string? ConflictProgress { get; init; }
        public bool? Anarchy { get; init; }

        public SystemPowerplay ToSystem() => new(
            SystemAddress,
            Name,
            X,
            Y,
            Z,
            ObservedAt,
            State,
            ControllingPower,
            Powers,
            ControlProgress,
            Reinforcement,
            Undermining,
            ConflictProgress is null ? new Dictionary<string, double>() : JsonSerializer.Deserialize<Dictionary<string, double>>(ConflictProgress)!,
            Anarchy);
    }
}
