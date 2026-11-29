using System.Diagnostics;
using System.Text.Json;
using Dapper;
using Npgsql;
using NpgsqlTypes;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Palworld.ServerData.Application.Data;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;

namespace Tools.Api.Modules.Palworld.ServerData.Infrastructure;

// Écriture d'un snapshot serveur. Tout se joue dans la transaction ouverte par l'importeur.
//
// Chaque upsert est conditionné par `last_seen_at <= EXCLUDED.last_seen_at` : un snapshot plus
// ancien importé en retard n'écrase jamais un état plus récent.
//
// Bases, guildes et joueurs disparus sont **marqués** absents, pas supprimés :
// pal_instance_snapshot référence base_id pour tout l'historique des Pals.
public sealed class PostgresServerDataRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session,
    ILogger<PostgresServerDataRepository> logger) : IServerDataRepository
{
    private const int PalBatchSize = 500;

    private const string PalInstanceUpsertSql = """
        INSERT INTO tools_palworld.pal_instance
            (instance_id, character_id, pal_id, is_alpha, owner_player_uid, base_id, storage_location, container_id,
             gender, favorite_index, passive_skill_ids, rank, iv_hp, iv_attack, iv_defense, current_hp,
             base_hp, base_melee_attack, base_shot_attack, base_defense, base_support, base_craft_speed,
             base_work_suitability, work_suitability_add_ranks, is_present, level, exp, full_stomach,
             is_sick, workable_type, task_id, work_state, current_work_amount, required_work_amount,
             first_seen_at, last_seen_at)
        VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13, $14, $15, $16, $17, $18, $19, $20,
                $21, $22, $23, $24, TRUE, $25, $26, $27, $28, $29, $30, $31, $32, $33, $34, $34)
        ON CONFLICT (instance_id) DO UPDATE SET
            character_id = EXCLUDED.character_id, pal_id = EXCLUDED.pal_id, is_alpha = EXCLUDED.is_alpha,
            owner_player_uid = EXCLUDED.owner_player_uid, base_id = EXCLUDED.base_id,
            storage_location = EXCLUDED.storage_location, container_id = EXCLUDED.container_id,
            gender = EXCLUDED.gender, favorite_index = EXCLUDED.favorite_index,
            passive_skill_ids = EXCLUDED.passive_skill_ids, rank = EXCLUDED.rank, iv_hp = EXCLUDED.iv_hp,
            iv_attack = EXCLUDED.iv_attack, iv_defense = EXCLUDED.iv_defense, current_hp = EXCLUDED.current_hp,
            base_hp = EXCLUDED.base_hp, base_melee_attack = EXCLUDED.base_melee_attack,
            base_shot_attack = EXCLUDED.base_shot_attack, base_defense = EXCLUDED.base_defense,
            base_support = EXCLUDED.base_support, base_craft_speed = EXCLUDED.base_craft_speed,
            base_work_suitability = EXCLUDED.base_work_suitability,
            work_suitability_add_ranks = EXCLUDED.work_suitability_add_ranks,
            is_present = TRUE, level = EXCLUDED.level, exp = EXCLUDED.exp, full_stomach = EXCLUDED.full_stomach,
            is_sick = EXCLUDED.is_sick, workable_type = EXCLUDED.workable_type, task_id = EXCLUDED.task_id,
            work_state = EXCLUDED.work_state, current_work_amount = EXCLUDED.current_work_amount,
            required_work_amount = EXCLUDED.required_work_amount, last_seen_at = EXCLUDED.last_seen_at
        WHERE tools_palworld.pal_instance.last_seen_at <= EXCLUDED.last_seen_at
        """;

    private const string PalSnapshotInsertSql = """
        INSERT INTO tools_palworld.pal_instance_snapshot
            (instance_id, captured_at, base_id, level, exp, full_stomach, is_sick, workable_type, task_id,
             work_state, current_work_amount, required_work_amount)
        VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12)
        ON CONFLICT (instance_id, captured_at) DO NOTHING
        """;

    public async Task<bool> IsFileAlreadyImported(string fileName)
    {
        await using var connection = await dataSource.OpenConnectionAsync();
        var count = await connection.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM tools_palworld.server_snapshot_import WHERE file_name = @FileName",
            new { FileName = fileName }));

        return count > 0;
    }

    public async Task ImportSnapshot(
        string fileName, ServerSnapshotData data, IReadOnlyDictionary<string, long> palIdByTribeUpper)
    {
        var connection = session.Connection
            ?? throw new InvalidOperationException("L'import d'un snapshot exige une transaction ouverte.");
        var extractedAt = DateTime.SpecifyKind(data.ExtractedAt, DateTimeKind.Utc);
        var total = Stopwatch.StartNew();

        var phase = Stopwatch.StartNew();
        var playerCount = 0;
        foreach (var guild in data.Guilds)
        {
            await UpsertGuild(connection, guild, extractedAt);
            foreach (var player in guild.Players)
            {
                await UpsertPlayer(connection, player, guild.GuildId, extractedAt);
                playerCount++;
            }
        }
        logger.LogInformation(
            "Import Palworld {FileName} : guildes={Guilds} joueurs={Players} en {ElapsedMs} ms",
            fileName, data.Guilds.Count, playerCount, phase.ElapsedMilliseconds);

        phase.Restart();
        foreach (var @base in data.Bases)
        {
            await UpsertBase(connection, @base, extractedAt);
        }
        logger.LogInformation(
            "Import Palworld {FileName} : bases={Bases} en {ElapsedMs} ms",
            fileName, data.Bases.Count, phase.ElapsedMilliseconds);

        // Après les upserts : les entités du snapshot portent désormais extractedAt, celles qui
        // gardent une date antérieure ont disparu du serveur. Les Pals sont marqués avant leur
        // upsert, qui remet `is_present` à TRUE pour ceux du snapshot.
        phase.Restart();
        await MarkMissingAsNotPresent(connection, "pal_instance", extractedAt);
        var missingBases = await MarkMissingAsNotPresent(connection, "base", extractedAt);
        var missingGuilds = await MarkMissingAsNotPresent(connection, "guild", extractedAt);
        var missingPlayers = await MarkMissingAsNotPresent(connection, "player", extractedAt);
        logger.LogInformation(
            "Import Palworld {FileName} : disparus bases={Bases} guildes={Guilds} joueurs={Players} en {ElapsedMs} ms",
            fileName, missingBases, missingGuilds, missingPlayers, phase.ElapsedMilliseconds);

        phase.Restart();
        await BatchUpsertPalInstances(connection, data.PalInstances, palIdByTribeUpper, extractedAt);
        await BatchInsertSnapshots(connection, data.PalInstances, extractedAt);
        logger.LogInformation(
            "Import Palworld {FileName} : pals={Pals} en {ElapsedMs} ms",
            fileName, data.PalInstances.Count, phase.ElapsedMilliseconds);

        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_palworld.server_snapshot_import (file_name, extracted_at, guild_count, base_count, pal_count)
            VALUES (@FileName, @ExtractedAt, @GuildCount, @BaseCount, @PalCount)
            """,
            new
            {
                FileName = fileName,
                ExtractedAt = extractedAt,
                GuildCount = data.Guilds.Count,
                BaseCount = data.Bases.Count,
                PalCount = data.PalInstances.Count
            },
            session.Transaction));

        logger.LogInformation("Import Palworld {FileName} : base de données à jour en {ElapsedMs} ms", fileName, total.ElapsedMilliseconds);
    }

    private Task UpsertGuild(NpgsqlConnection connection, GuildSnapshotData guild, DateTime extractedAt) =>
        connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_palworld.guild (guild_id, name, first_seen_at, last_seen_at)
            VALUES (@GuildId, @Name, @ExtractedAt, @ExtractedAt)
            ON CONFLICT (guild_id) DO UPDATE SET name = EXCLUDED.name, last_seen_at = EXCLUDED.last_seen_at,
                is_present = TRUE
            WHERE tools_palworld.guild.last_seen_at <= EXCLUDED.last_seen_at
            """,
            new { guild.GuildId, guild.Name, ExtractedAt = extractedAt },
            session.Transaction));

    private Task UpsertPlayer(NpgsqlConnection connection, PlayerSnapshotData player, Guid? guildId, DateTime extractedAt) =>
        connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_palworld.player (player_uid, name, guild_id, last_online_real_time, first_seen_at, last_seen_at)
            VALUES (@PlayerUid, @Name, @GuildId, @LastOnlineRealTime, @ExtractedAt, @ExtractedAt)
            ON CONFLICT (player_uid) DO UPDATE SET name = EXCLUDED.name, guild_id = EXCLUDED.guild_id,
                last_online_real_time = EXCLUDED.last_online_real_time, last_seen_at = EXCLUDED.last_seen_at,
                is_present = TRUE
            WHERE tools_palworld.player.last_seen_at <= EXCLUDED.last_seen_at
            """,
            new { player.PlayerUid, player.Name, GuildId = guildId, player.LastOnlineRealTime, ExtractedAt = extractedAt },
            session.Transaction));

    private Task UpsertBase(NpgsqlConnection connection, BaseSnapshotData @base, DateTime extractedAt) =>
        connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO tools_palworld.base
                (base_id, guild_id, position_x, position_y, position_z, rotation_x, rotation_y, rotation_z, rotation_w,
                 area_range, first_seen_at, last_seen_at)
            VALUES (@BaseId, @GuildId, @PositionX, @PositionY, @PositionZ, @RotationX, @RotationY, @RotationZ, @RotationW,
                    @AreaRange, @ExtractedAt, @ExtractedAt)
            ON CONFLICT (base_id) DO UPDATE SET guild_id = EXCLUDED.guild_id,
                position_x = EXCLUDED.position_x, position_y = EXCLUDED.position_y, position_z = EXCLUDED.position_z,
                rotation_x = EXCLUDED.rotation_x, rotation_y = EXCLUDED.rotation_y, rotation_z = EXCLUDED.rotation_z,
                rotation_w = EXCLUDED.rotation_w, area_range = EXCLUDED.area_range, last_seen_at = EXCLUDED.last_seen_at,
                is_present = TRUE
            WHERE tools_palworld.base.last_seen_at <= EXCLUDED.last_seen_at
            """,
            new
            {
                @base.BaseId, @base.GuildId, @base.PositionX, @base.PositionY, @base.PositionZ,
                @base.RotationX, @base.RotationY, @base.RotationZ, @base.RotationW, @base.AreaRange,
                ExtractedAt = extractedAt
            },
            session.Transaction));

    // Le nom de table est une constante de cette classe, jamais une donnée reçue.
    private Task<int> MarkMissingAsNotPresent(NpgsqlConnection connection, string table, DateTime extractedAt) =>
        connection.ExecuteAsync(new CommandDefinition(
            $"""
            UPDATE tools_palworld.{table}
            SET is_present = FALSE
            WHERE is_present = TRUE AND last_seen_at < @ExtractedAt
            """,
            new { ExtractedAt = extractedAt },
            session.Transaction));

    private async Task BatchUpsertPalInstances(
        NpgsqlConnection connection,
        List<PalInstanceSnapshotData> pals,
        IReadOnlyDictionary<string, long> palIdByTribeUpper,
        DateTime extractedAt)
    {
        foreach (var chunk in pals.Chunk(PalBatchSize))
        {
            await using var batch = new NpgsqlBatch(connection, session.Transaction);
            foreach (var pal in chunk)
            {
                var command = new NpgsqlBatchCommand(PalInstanceUpsertSql);
                AddValues(command,
                    pal.InstanceId, pal.CharacterId, ResolvePalId(pal, palIdByTribeUpper), pal.IsAlpha,
                    pal.OwnerPlayerUid, pal.BaseId, pal.StorageLocation, pal.ContainerId,
                    pal.Gender, pal.FavoriteIndex, pal.PassiveSkillIds.ToArray(), pal.Rank,
                    pal.IvHp, pal.IvAttack, pal.IvDefense, pal.CurrentHp,
                    pal.BaseHp, pal.BaseMeleeAttack, pal.BaseShotAttack, pal.BaseDefense,
                    pal.BaseSupport, pal.BaseCraftSpeed);
                command.Parameters.Add(Jsonb(pal.BaseWorkSuitability));
                command.Parameters.Add(Jsonb(pal.WorkSuitabilityAddRanks));
                AddValues(command,
                    pal.Level, pal.Exp, pal.FullStomach, pal.IsSick, pal.WorkableType, pal.TaskId,
                    pal.WorkState, pal.CurrentWorkAmount, pal.RequiredWorkAmount, extractedAt);
                batch.BatchCommands.Add(command);
            }

            await batch.ExecuteNonQueryAsync();
        }
    }

    // Seuls les Pals rattachés à une base ont un historique.
    private async Task BatchInsertSnapshots(NpgsqlConnection connection, List<PalInstanceSnapshotData> pals, DateTime extractedAt)
    {
        foreach (var chunk in pals.Where(pal => pal.BaseId is not null).Chunk(PalBatchSize))
        {
            await using var batch = new NpgsqlBatch(connection, session.Transaction);
            foreach (var pal in chunk)
            {
                var command = new NpgsqlBatchCommand(PalSnapshotInsertSql);
                AddValues(command,
                    pal.InstanceId, extractedAt, pal.BaseId, pal.Level, pal.Exp, pal.FullStomach, pal.IsSick,
                    pal.WorkableType, pal.TaskId, pal.WorkState, pal.CurrentWorkAmount, pal.RequiredWorkAmount);
                batch.BatchCommands.Add(command);
            }

            await batch.ExecuteNonQueryAsync();
        }
    }

    private static long? ResolvePalId(PalInstanceSnapshotData pal, IReadOnlyDictionary<string, long> palIdByTribeUpper) =>
        pal.CharacterIdWithoutBossPrefix is { } characterId
        && palIdByTribeUpper.TryGetValue(characterId.ToUpperInvariant(), out var palId)
            ? palId
            : null;

    private static void AddValues(NpgsqlBatchCommand command, params object?[] values)
    {
        foreach (var value in values)
        {
            command.Parameters.Add(new NpgsqlParameter { Value = value ?? DBNull.Value });
        }
    }

    private static NpgsqlParameter Jsonb(Dictionary<string, int> value) =>
        new() { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = JsonSerializer.Serialize(value) };
}
