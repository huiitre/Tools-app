namespace Tools.Api.Modules.Palworld.ServerData.Application.Views;

public sealed record PlayerSummaryView(Guid PlayerUid, string Name, long? LastOnlineRealTime);

public sealed record BaseSummaryView(
    Guid BaseId,
    int PalCount,
    double? PositionX,
    double? PositionY,
    double? PositionZ,
    double? RotationX,
    double? RotationY,
    double? RotationZ,
    double? RotationW,
    double? AreaRange);

public sealed record GuildSummaryView(
    Guid GuildId,
    string Name,
    List<PlayerSummaryView> Players,
    List<BaseSummaryView> Bases);

public sealed record PalInstanceSummaryView(
    Guid InstanceId,
    string CharacterId,
    long? PalId,
    string? PalName,
    string? PalImageUrl,
    int? PalFoodAmount,
    bool IsAlpha,
    Guid? OwnerPlayerUid,
    int? Level,
    int? Exp,
    decimal? FullStomach,
    bool? IsSick,
    string? WorkableType,
    string? TaskId,
    int? WorkState,
    decimal? CurrentWorkAmount,
    decimal? RequiredWorkAmount,
    DateTime FirstSeenAt,
    DateTime LastSeenAt);

public sealed record PalInstanceSnapshotView(
    DateTime CapturedAt,
    int? Level,
    int? Exp,
    decimal? FullStomach,
    bool? IsSick,
    string? WorkableType,
    string? TaskId,
    int? WorkState,
    decimal? CurrentWorkAmount,
    decimal? RequiredWorkAmount);

public sealed record ServerPalInventoryView(
    Guid InstanceId,
    long? PalId,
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
    DateTime LastSeenAt);

// `lastSyncedAt` : date d'extraction du snapshot le plus récent importé, null avant le premier.
public sealed record ServerDataInventoryView(
    DateTime? LastSyncedAt,
    List<GuildSummaryView> Guilds,
    List<ServerPalInventoryView> Pals);
