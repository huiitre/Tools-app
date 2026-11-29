namespace Tools.Api.Modules.Palworld.ServerData.Application.Data;

// Un snapshot de l'extracteur serveur (Level.sav lu toutes les 2 minutes), tel qu'il sera importé.
public sealed record ServerSnapshotData(
    DateTime ExtractedAt,
    List<GuildSnapshotData> Guilds,
    List<BaseSnapshotData> Bases,
    List<PalInstanceSnapshotData> PalInstances);

public sealed record GuildSnapshotData(Guid? GuildId, string? Name, List<PlayerSnapshotData> Players);

public sealed record PlayerSnapshotData(Guid? PlayerUid, string? Name, long? LastOnlineRealTime);

public sealed record BaseSnapshotData(
    Guid? BaseId,
    Guid? GuildId,
    double? PositionX,
    double? PositionY,
    double? PositionZ,
    double? RotationX,
    double? RotationY,
    double? RotationZ,
    double? RotationW,
    double? AreaRange);

public sealed record PalInstanceSnapshotData(
    Guid? InstanceId,
    string? CharacterId,
    Guid? OwnerPlayerUid,
    Guid? BaseId,
    string StorageLocation,
    Guid? ContainerId,
    string? Gender,
    int? FavoriteIndex,
    List<string> PassiveSkillIds,
    int? Rank,
    int? IvHp,
    int? IvAttack,
    int? IvDefense,
    decimal? CurrentHp,
    int? BaseHp,
    int? BaseMeleeAttack,
    int? BaseShotAttack,
    int? BaseDefense,
    int? BaseSupport,
    int? BaseCraftSpeed,
    Dictionary<string, int> BaseWorkSuitability,
    Dictionary<string, int> WorkSuitabilityAddRanks,
    int? Level,
    int? Exp,
    decimal? FullStomach,
    bool? IsSick,
    string? WorkableType,
    string? TaskId,
    int? WorkState,
    decimal? CurrentWorkAmount,
    decimal? RequiredWorkAmount)
{
    private const string BossPrefix = "BOSS_";

    // Un alpha porte la tribe de son espèce préfixée de « BOSS_ ».
    public bool IsAlpha => CharacterId?.StartsWith(BossPrefix, StringComparison.OrdinalIgnoreCase) == true;

    public string? CharacterIdWithoutBossPrefix =>
        IsAlpha ? CharacterId![BossPrefix.Length..] : CharacterId;
}

public sealed record PendingSnapshotFile(string Path, string FileName);

public sealed record ServerDataSyncReport(int FilesImported, int FilesAlreadyImportedButNotMoved, int FilesFailed);
