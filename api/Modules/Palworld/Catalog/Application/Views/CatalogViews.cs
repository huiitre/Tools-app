namespace Tools.Api.Modules.Palworld.Catalog.Application.Views;

public sealed record ElementSummaryView(long Id, string Name, string? IconUrl);

public sealed record WorkSuitabilitySummaryView(
    long Id,
    string Slug,
    string Name,
    string? IconUrl,
    int Level,
    int? MaxLevel,
    int? StarSegments,
    int? EmptySegments,
    bool IsPriority);

public sealed record PassiveSkillSummaryView(long Id, string Name, string? Tooltip, string? RankIconUrl);

public sealed record ActiveSkillSummaryView(
    long Id,
    string Slug,
    string Category,
    string Name,
    string? IconUrl,
    ElementSummaryView? Element,
    decimal? Cooldown,
    int? Power,
    string? StatusEffect,
    string? Description,
    int UnlockLevel);

public sealed record PartnerSkillRankSummaryView(int SortOrder, string LevelLabel, string Detail);

public sealed record PartnerSkillSummaryView(
    string Title,
    string? Description,
    string? IconUrl,
    List<PartnerSkillRankSummaryView> Ranks);

public sealed record DropSummaryView(
    long ItemId,
    string ItemSlug,
    string ItemName,
    string? ItemIconUrl,
    int? QuantityMin,
    int? QuantityMax,
    decimal? ProbabilityPercent,
    string? LevelLabel);

public sealed record PalListItemView(
    long Id,
    string Tribe,
    int? PaldexIndex,
    string? PaldexSuffix,
    string Name,
    string? ImageUrl,
    string? Description,
    int? Rarity,
    string? Size,
    int? BaseHp,
    int? BaseAttack,
    int? BaseDefense,
    int? BaseWorkSpeed,
    int? BaseSupport,
    int? FoodAmount,
    int? RunSpeed,
    int? RideSprintSpeed,
    decimal? CaptureRateCorrect,
    decimal? MaleProbability,
    int? CombiRank,
    int? CombiDuplicatePriority,
    bool IgnoreCombi,
    int? Price,
    string? BestWorkSuitabilityLabel,
    int? FoodGaugeFilled,
    int? FoodGaugeEmpty,
    string? FoodGaugeIconUrl,
    List<ElementSummaryView> Elements,
    List<WorkSuitabilitySummaryView> WorkSuitabilities,
    List<PassiveSkillSummaryView> PassiveSkills,
    List<ActiveSkillSummaryView> ActiveSkills,
    PartnerSkillSummaryView? PartnerSkill,
    List<DropSummaryView> Drops);

public sealed record ItemCatalogView(
    long Id,
    string Slug,
    string Name,
    string? IconUrl,
    string? Category,
    int? Price,
    bool SoldByMerchant);

public sealed record PassiveSkillCatalogItemView(
    string Id,
    string Name,
    string? Description,
    int Rank,
    string? RankIconUrl,
    bool Negative,
    bool WorldTree);

public sealed record ShopCurrencyView(string ItemId, string? Name, string? IconUrl);

public sealed record MerchantOfferView(
    long ItemId,
    string ItemSlug,
    string ItemName,
    string? ItemIconUrl,
    int? ItemMaxStackCount,
    int Price,
    int QuantityPerPurchase,
    string ProductType);

public sealed record MerchantView(
    long Id,
    string ExternalId,
    string Code,
    string? Name,
    string? PortraitUrl,
    int? RestockMinute,
    ShopCurrencyView Currency,
    List<MerchantOfferView> Offers);
