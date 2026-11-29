using System.Text.Json;
using Dapper;
using Npgsql;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Infrastructure;

// Lectures des données serveur importées. Guildes, joueurs, bases et inventaire ne montrent que ce
// qui est encore présent sur le serveur ; les Pals d'une base et l'historique, tout ce qui a existé.
public sealed class PostgresServerDataQueryRepository(NpgsqlDataSource dataSource)
    : IGuildQueryRepository, IPalInstanceQueryRepository, IServerInventoryQueryRepository
{
    public async Task<List<GuildSummaryView>> FindAllWithMembersAndBases()
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var guilds = await connection.QueryAsync<GuildRow>(
            "SELECT guild_id AS GuildId, name AS Name FROM tools_palworld.guild WHERE is_present ORDER BY name");

        var players = (await connection.QueryAsync<PlayerRow>("""
            SELECT guild_id AS GuildId, player_uid AS PlayerUid, name AS Name, last_online_real_time AS LastOnlineRealTime
            FROM tools_palworld.player
            WHERE guild_id IS NOT NULL AND is_present
            ORDER BY name
            """))
            .GroupBy(row => row.GuildId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new PlayerSummaryView(row.PlayerUid, row.Name, row.LastOnlineRealTime))
                .ToList());

        var bases = (await connection.QueryAsync<BaseRow>("""
            SELECT b.guild_id AS GuildId, b.base_id AS BaseId, count(pi.instance_id)::int AS PalCount,
                   b.position_x AS PositionX, b.position_y AS PositionY, b.position_z AS PositionZ,
                   b.rotation_x AS RotationX, b.rotation_y AS RotationY, b.rotation_z AS RotationZ,
                   b.rotation_w AS RotationW, b.area_range AS AreaRange
            FROM tools_palworld.base b
            LEFT JOIN tools_palworld.pal_instance pi ON pi.base_id = b.base_id AND pi.is_present = TRUE
            WHERE b.is_present
            GROUP BY b.guild_id, b.base_id
            """))
            .GroupBy(row => row.GuildId)
            .ToDictionary(group => group.Key, group => group
                .Select(row => new BaseSummaryView(
                    row.BaseId, row.PalCount, row.PositionX, row.PositionY, row.PositionZ,
                    row.RotationX, row.RotationY, row.RotationZ, row.RotationW, row.AreaRange))
                .ToList());

        return guilds
            .Select(guild => new GuildSummaryView(
                guild.GuildId,
                guild.Name,
                players.GetValueOrDefault(guild.GuildId) ?? [],
                bases.GetValueOrDefault(guild.GuildId) ?? []))
            .ToList();
    }

    public async Task<List<PalInstanceSummaryView>> FindByBaseId(Guid baseId)
    {
        const string sql = """
            SELECT pi.instance_id AS InstanceId, pi.character_id AS CharacterId, pi.pal_id AS PalId,
                   p.name AS PalName, p.image_url AS PalImageUrl, p.food_amount AS PalFoodAmount,
                   pi.is_alpha AS IsAlpha, pi.owner_player_uid AS OwnerPlayerUid, pi.level AS Level, pi.exp AS Exp,
                   pi.full_stomach AS FullStomach, pi.is_sick AS IsSick, pi.workable_type AS WorkableType,
                   pi.task_id AS TaskId, pi.work_state AS WorkState, pi.current_work_amount AS CurrentWorkAmount,
                   pi.required_work_amount AS RequiredWorkAmount, pi.first_seen_at AS FirstSeenAt,
                   pi.last_seen_at AS LastSeenAt
            FROM tools_palworld.pal_instance pi
            LEFT JOIN tools_palworld.pal p ON p.id = pi.pal_id
            WHERE pi.base_id = @BaseId
            ORDER BY p.name NULLS LAST, pi.character_id
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<PalInstanceRow>(new CommandDefinition(sql, new { BaseId = baseId }));

        return rows
            .Select(row => new PalInstanceSummaryView(
                row.InstanceId, row.CharacterId, row.PalId, row.PalName, row.PalImageUrl, row.PalFoodAmount,
                row.IsAlpha, row.OwnerPlayerUid, row.Level, row.Exp, row.FullStomach, row.IsSick, row.WorkableType,
                row.TaskId, row.WorkState, row.CurrentWorkAmount, row.RequiredWorkAmount,
                Utc(row.FirstSeenAt), Utc(row.LastSeenAt)))
            .ToList();
    }

    public async Task<List<PalInstanceSnapshotView>> FindHistoryByInstanceId(Guid instanceId)
    {
        const string sql = """
            SELECT captured_at AS CapturedAt, level AS Level, exp AS Exp, full_stomach AS FullStomach, is_sick AS IsSick,
                   workable_type AS WorkableType, task_id AS TaskId, work_state AS WorkState,
                   current_work_amount AS CurrentWorkAmount, required_work_amount AS RequiredWorkAmount
            FROM tools_palworld.pal_instance_snapshot
            WHERE instance_id = @InstanceId
            ORDER BY captured_at
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<SnapshotRow>(new CommandDefinition(sql, new { InstanceId = instanceId }));

        return rows
            .Select(row => new PalInstanceSnapshotView(
                Utc(row.CapturedAt), row.Level, row.Exp, row.FullStomach, row.IsSick, row.WorkableType,
                row.TaskId, row.WorkState, row.CurrentWorkAmount, row.RequiredWorkAmount))
            .ToList();
    }

    public async Task<DateTime?> FindLastSyncedAt()
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var lastSyncedAt = await connection.ExecuteScalarAsync<DateTime?>(
            "SELECT MAX(extracted_at) FROM tools_palworld.server_snapshot_import");

        return lastSyncedAt is { } value ? Utc(value) : null;
    }

    // Uniquement les Pals présents et rattachés à une espèce connue du catalogue.
    public async Task<List<ServerPalInventoryView>> FindPresentPals()
    {
        const string sql = """
            SELECT instance_id AS InstanceId, pal_id AS PalId, owner_player_uid AS OwnerPlayerUid, base_id AS BaseId,
                   storage_location AS StorageLocation, container_id AS ContainerId, gender AS Gender,
                   favorite_index AS FavoriteIndex, passive_skill_ids AS PassiveSkillIds, rank AS Rank,
                   iv_hp AS IvHp, iv_attack AS IvAttack, iv_defense AS IvDefense, current_hp AS CurrentHp,
                   base_hp AS BaseHp, base_melee_attack AS BaseMeleeAttack, base_shot_attack AS BaseShotAttack,
                   base_defense AS BaseDefense, base_support AS BaseSupport, base_craft_speed AS BaseCraftSpeed,
                   base_work_suitability::text AS BaseWorkSuitability,
                   work_suitability_add_ranks::text AS WorkSuitabilityAddRanks,
                   level AS Level, last_seen_at AS LastSeenAt
            FROM tools_palworld.pal_instance
            WHERE is_present = TRUE AND pal_id IS NOT NULL
            ORDER BY pal_id, instance_id
            """;

        await using var connection = await dataSource.OpenConnectionAsync();
        var rows = await connection.QueryAsync<InventoryRow>(new CommandDefinition(sql));

        return rows
            .Select(row => new ServerPalInventoryView(
                row.InstanceId, row.PalId, row.OwnerPlayerUid, row.BaseId, row.StorageLocation, row.ContainerId,
                row.Gender, row.FavoriteIndex, row.PassiveSkillIds?.OfType<string>().ToList() ?? [],
                row.Rank, row.IvHp, row.IvAttack, row.IvDefense, row.CurrentHp, row.BaseHp, row.BaseMeleeAttack,
                row.BaseShotAttack, row.BaseDefense, row.BaseSupport, row.BaseCraftSpeed,
                JsonIntMap(row.BaseWorkSuitability), JsonIntMap(row.WorkSuitabilityAddRanks),
                row.Level, Utc(row.LastSeenAt)))
            .ToList();
    }

    // Une valeur illisible vaut une table vide, plutôt que de faire échouer tout l'inventaire.
    private static Dictionary<string, int> JsonIntMap(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return [];
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, int>>(value) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private sealed class GuildRow
    {
        public Guid GuildId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class PlayerRow
    {
        public Guid GuildId { get; set; }
        public Guid PlayerUid { get; set; }
        public string Name { get; set; } = string.Empty;
        public long? LastOnlineRealTime { get; set; }
    }

    private sealed class BaseRow
    {
        public Guid GuildId { get; set; }
        public Guid BaseId { get; set; }
        public int PalCount { get; set; }
        public double? PositionX { get; set; }
        public double? PositionY { get; set; }
        public double? PositionZ { get; set; }
        public double? RotationX { get; set; }
        public double? RotationY { get; set; }
        public double? RotationZ { get; set; }
        public double? RotationW { get; set; }
        public double? AreaRange { get; set; }
    }

    private sealed class PalInstanceRow
    {
        public Guid InstanceId { get; set; }
        public string CharacterId { get; set; } = string.Empty;
        public long? PalId { get; set; }
        public string? PalName { get; set; }
        public string? PalImageUrl { get; set; }
        public int? PalFoodAmount { get; set; }
        public bool IsAlpha { get; set; }
        public Guid? OwnerPlayerUid { get; set; }
        public int? Level { get; set; }
        public int? Exp { get; set; }
        public decimal? FullStomach { get; set; }
        public bool? IsSick { get; set; }
        public string? WorkableType { get; set; }
        public string? TaskId { get; set; }
        public int? WorkState { get; set; }
        public decimal? CurrentWorkAmount { get; set; }
        public decimal? RequiredWorkAmount { get; set; }
        public DateTime FirstSeenAt { get; set; }
        public DateTime LastSeenAt { get; set; }
    }

    private sealed class SnapshotRow
    {
        public DateTime CapturedAt { get; set; }
        public int? Level { get; set; }
        public int? Exp { get; set; }
        public decimal? FullStomach { get; set; }
        public bool? IsSick { get; set; }
        public string? WorkableType { get; set; }
        public string? TaskId { get; set; }
        public int? WorkState { get; set; }
        public decimal? CurrentWorkAmount { get; set; }
        public decimal? RequiredWorkAmount { get; set; }
    }

    private sealed class InventoryRow
    {
        public Guid InstanceId { get; set; }
        public long? PalId { get; set; }
        public Guid? OwnerPlayerUid { get; set; }
        public Guid? BaseId { get; set; }
        public string StorageLocation { get; set; } = string.Empty;
        public Guid? ContainerId { get; set; }
        public string? Gender { get; set; }
        public int? FavoriteIndex { get; set; }
        public string?[]? PassiveSkillIds { get; set; }
        public int? Rank { get; set; }
        public int? IvHp { get; set; }
        public int? IvAttack { get; set; }
        public int? IvDefense { get; set; }
        public decimal? CurrentHp { get; set; }
        public int? BaseHp { get; set; }
        public int? BaseMeleeAttack { get; set; }
        public int? BaseShotAttack { get; set; }
        public int? BaseDefense { get; set; }
        public int? BaseSupport { get; set; }
        public int? BaseCraftSpeed { get; set; }
        public string? BaseWorkSuitability { get; set; }
        public string? WorkSuitabilityAddRanks { get; set; }
        public int? Level { get; set; }
        public DateTime LastSeenAt { get; set; }
    }
}
