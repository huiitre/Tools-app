namespace Tools.Api.Modules.Palworld.Sync.Application.Data;

// Ce que l'extracteur publie, déjà résolu (noms traduits, URLs d'images construites).

public sealed record ItemSyncData(string Slug, string Name, string? IconUrl, int? Price, int? MaxStackCount, string? Category);

// `PalElementType` est le vocabulaire brut du pak (« Earth »), celui qu'utilisent les Pals et les
// compétences ; `Code` est celui de la fiche (« Ground »). Ils diffèrent.
public sealed record ElementSyncData(string ExternalCode, string? Code, string? PalElementType, string? Name, string? IconUrl);

public sealed record WorkSuitabilitySyncData(string ExternalCode, string? Slug, string? Name, string? IconUrl);

public sealed record WorkPrioritySyncData(string Code, string? Name, string? IconUrl, string? WorkSuitabilitySlug, int Priority);

public sealed record SkillSyncData(
    string Slug,
    string? Category,
    string Name,
    string? IconUrl,
    string? ElementExternalCode,
    decimal? Cooldown,
    int? Power,
    string? StatusEffect,
    string? Description,
    string? SourceUrl,
    string RawPayloadJson,
    DateTime FetchedAt);

public sealed record PassiveSkillSyncData(
    string Id,
    string? Name,
    string? Description,
    int Rank,
    bool Negative,
    bool WorldTree,
    string? RankIconUrl,
    string RawPayloadJson);

public sealed record PalElementSyncData(string? ElementName, int SortOrder);

public sealed record PalWorkSuitabilitySyncData(string Slug, int Level, int? MaxLevel, bool Priority);

public sealed record PalActiveSkillSyncData(string? SkillName, int UnlockLevel, int SortOrder);

public sealed record PalPassiveSkillSyncData(string? Name);

public sealed record PalDropSyncData(
    string? ItemSlug,
    int? QuantityMin,
    int? QuantityMax,
    decimal? ProbabilityPercent,
    string? LevelLabel,
    int SortOrder);

public sealed record PalSyncData(
    string Tribe,
    int? PaldexIndex,
    string? Name,
    string? Size,
    int? Rarity,
    int? BaseHp,
    int? BaseAttack,
    int? BaseDefense,
    int? BaseWorkSpeed,
    int? BaseSupport,
    int? RunSpeed,
    int? RideSprintSpeed,
    decimal? CaptureRateCorrect,
    decimal? MaleProbability,
    int? CombiRank,
    int? CombiDuplicatePriority,
    bool IgnoreCombi,
    int? Price,
    string? BestWorkSuitabilityLabel,
    string? ImageUrl,
    string? Description,
    List<PalElementSyncData> Elements,
    List<PalWorkSuitabilitySyncData> WorkSuitabilities,
    List<PalActiveSkillSyncData> ActiveSkills,
    List<PalPassiveSkillSyncData> PassiveSkills,
    List<PalDropSyncData> Drops,
    string RawPayloadJson,
    DateTime FetchedAt);

public sealed record BreedingExceptionSyncData(
    string? ParentATribe,
    string? ParentAGenderCode,
    string? ParentBTribe,
    string? ParentBGenderCode,
    string? ChildTribe);

public sealed record MerchantOfferSyncData(string? ItemSlug, int Price, int QuantityPerPurchase, string? ProductType);

public sealed record MerchantSyncData(
    string ExternalId,
    string? Code,
    string? Name,
    string? PortraitUrl,
    int? RestockMinute,
    string? CurrencyItemId,
    List<MerchantOfferSyncData> Offers);

// Lignes déjà en base, comparées à l'extraction.

public sealed record ElementRef(long Id, string ExternalCode, string? Code, string Name, string? IconUrl);

public sealed record WorkSuitabilityRef(long Id, string ExternalCode, string Slug, string Name, string? IconUrl);

public sealed record WorkPriorityRef(long Id, string Code, string Name, string? IconUrl, long? WorkSuitabilityId, int Priority);

public sealed record SkillRef(
    long Id,
    string Slug,
    string Category,
    string Name,
    string? IconUrl,
    long? ElementId,
    decimal? Cooldown,
    int? Power,
    string? StatusEffect,
    string? Description);

public sealed record PalRef(
    long Id,
    string Tribe,
    int? PaldexIndex,
    string Name,
    string? Size,
    int? Rarity,
    int? BaseHp,
    int? BaseAttack,
    int? BaseDefense,
    int? BaseWorkSpeed,
    int? BaseSupport,
    int? RunSpeed,
    int? RideSprintSpeed,
    decimal? CaptureRateCorrect,
    decimal? MaleProbability,
    int? CombiRank,
    int? CombiDuplicatePriority,
    bool IgnoreCombi,
    int? Price,
    string? BestWorkSuitabilityLabel,
    string? ImageUrl,
    string? Description);

// Rapports renvoyés par POST /palworld/sync.

public sealed record PalworldSyncReport(int Created, int Updated, int Deleted);

public sealed record BreedingExceptionSyncReport(int Inserted, int Skipped);

public sealed record MerchantSyncReport(int MerchantsSynced, int MerchantsDeleted, int OffersSynced, int OffersSkipped);

public sealed record PalworldGlobalSyncReport(
    PalworldSyncReport Elements,
    PalworldSyncReport WorkSuitabilities,
    PalworldSyncReport WorkPriorities,
    PalworldSyncReport Skills,
    PalworldSyncReport PassiveSkills,
    PalworldSyncReport Pals,
    BreedingExceptionSyncReport BreedingExceptions,
    MerchantSyncReport Merchants);
