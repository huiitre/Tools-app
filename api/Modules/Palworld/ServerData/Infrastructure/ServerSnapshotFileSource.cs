using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Palworld.Common.Infrastructure;
using Tools.Api.Modules.Palworld.ServerData.Application.Data;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;

namespace Tools.Api.Modules.Palworld.ServerData.Infrastructure;

// Le dossier de l'extracteur serveur, monté dans le conteneur. C'est le seul accès disque de l'API
// pour Palworld : les snapshots ne sont pas publiés sur le CDN, et l'import les déplace.
public sealed class ServerSnapshotFileSource(IOptions<PalworldOptions> options) : IServerSnapshotSource
{
    private readonly PalworldServerDataOptions settings = options.Value.ServerData;

    private string ArchiveDirectory => System.IO.Path.Combine(settings.Path, "imported");

    public List<PendingSnapshotFile> ListPendingFiles()
    {
        if (!Directory.Exists(settings.Path))
        {
            throw AppException.Unavailable(
                "PALWORLD_SNAPSHOTS_UNAVAILABLE",
                $"Le dossier des snapshots Palworld est introuvable : {settings.Path}");
        }

        var cutoff = DateTime.UtcNow.AddSeconds(-settings.MinFileAgeSeconds);

        return new DirectoryInfo(settings.Path)
            .EnumerateFiles("*.json", SearchOption.TopDirectoryOnly)
            .Where(file => file.LastWriteTimeUtc < cutoff)
            .OrderBy(file => file.Name, StringComparer.Ordinal)
            .Select(file => new PendingSnapshotFile(file.FullName, file.Name))
            .ToList();
    }

    public async Task<ServerSnapshotData> ReadAndParse(PendingSnapshotFile file)
    {
        await using var stream = File.OpenRead(file.Path);
        using var document = await JsonDocument.ParseAsync(stream);
        var root = document.RootElement;

        var extractedAt = DateTimeOffset.Parse(
            root.Text("extracted_at") ?? throw new InvalidDataException($"extracted_at absent de {file.FileName}"),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal).UtcDateTime;

        return new ServerSnapshotData(
            extractedAt,
            root.Child("guilds").Items().Select(ParseGuild).ToList(),
            root.Child("bases").Items().Select(ParseBase).ToList(),
            root.Child("pals").Items().Select(ParsePalInstance).ToList());
    }

    public void Archive(PendingSnapshotFile file)
    {
        // La tâche de fond et la route manuelle peuvent voir le même fichier : s'il a déjà été
        // déplacé, l'archivage est fait.
        if (!File.Exists(file.Path)) return;

        Directory.CreateDirectory(ArchiveDirectory);
        var target = System.IO.Path.Combine(ArchiveDirectory, file.FileName);
        try
        {
            File.Move(file.Path, target, overwrite: true);
        }
        catch (IOException) when (!File.Exists(file.Path) && File.Exists(target))
        {
        }
    }

    private static GuildSnapshotData ParseGuild(JsonElement guild) => new(
        ParseGuid(guild.Text("guild_id")),
        guild.Text("guild_name"),
        guild.Child("players").Items()
            .Select(player => new PlayerSnapshotData(
                ParseGuid(player.Text("player_uid")),
                player.Text("player_name"),
                player.Long("last_online_real_time")))
            .ToList());

    // Position et rotation à plat, ou dans un « transform » selon la version de l'extracteur.
    private static BaseSnapshotData ParseBase(JsonElement @base)
    {
        var transform = @base.Child("transform");
        var position = ObjectOrFallback(@base.Child("position"), transform?.Child("translation"));
        var rotation = ObjectOrFallback(@base.Child("rotation"), transform?.Child("rotation"));

        return new BaseSnapshotData(
            ParseGuid(@base.Text("base_id")),
            ParseGuid(@base.Text("guild_id")),
            position?.Double("x"), position?.Double("y"), position?.Double("z"),
            rotation?.Double("x"), rotation?.Double("y"), rotation?.Double("z"), rotation?.Double("w"),
            @base.Double("area_range"));
    }

    private static JsonElement? ObjectOrFallback(JsonElement? primary, JsonElement? fallback) =>
        primary is { ValueKind: JsonValueKind.Object } ? primary : fallback;

    private static PalInstanceSnapshotData ParsePalInstance(JsonElement pal)
    {
        var work = pal.Child("work") is { ValueKind: JsonValueKind.Object } workObject ? workObject : (JsonElement?)null;
        var baseStats = pal.Child("base_stats");

        return new PalInstanceSnapshotData(
            ParseGuid(pal.Text("instance_id")),
            pal.Text("character_id"),
            ParseGuid(pal.Text("owner_player_uid")),
            ParseGuid(pal.Text("base_id")),
            pal.Text("storage_location") ?? "base",
            ParseGuid(pal.Text("container_id")),
            pal.Text("gender"),
            pal.Int("favorite_index"),
            pal.Child("passive_skill_ids").Items().Select(value => PalworldJson.AsText(value) ?? "null").ToList(),
            pal.Int("rank"),
            pal.Int("iv_hp"),
            pal.Int("iv_attack"),
            pal.Int("iv_defense"),
            ParseDecimal(pal, "current_hp"),
            baseStats?.Int("hp"),
            baseStats?.Int("meleeAttack"),
            baseStats?.Int("shotAttack"),
            baseStats?.Int("defense"),
            baseStats?.Int("support"),
            baseStats?.Int("craftSpeed"),
            ParseIntMap(pal.Child("base_work_suitability")),
            ParseIntMap(pal.Child("work_suitability_add_ranks")),
            pal.Int("level"),
            pal.Int("exp"),
            ParseDecimal(pal, "full_stomach"),
            pal.Bool("is_sick"),
            work?.Text("workable_type"),
            work?.Text("task_id"),
            work?.Int("state"),
            work is { } w1 ? ParseDecimal(w1, "current_work_amount") : null,
            work is { } w2 ? ParseDecimal(w2, "required_work_amount") : null);
    }

    private static Dictionary<string, int> ParseIntMap(JsonElement? node)
    {
        var result = new Dictionary<string, int>();
        foreach (var field in node.Fields())
        {
            if (PalworldJson.AsInt(field.Value.ValueKind == JsonValueKind.Null ? null : field.Value) is { } value)
            {
                result[field.Name] = value;
            }
        }

        return result;
    }

    // Lu en double, comme l'extracteur l'a écrit, puis gardé sous sa forme décimale la plus courte.
    private static decimal? ParseDecimal(JsonElement element, string name) =>
        element.Double(name) is { } value
            ? decimal.Parse(value.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture)
            : null;

    private static Guid? ParseGuid(string? raw) => string.IsNullOrWhiteSpace(raw) ? null : Guid.Parse(raw);
}
