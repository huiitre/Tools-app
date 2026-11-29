namespace Tools.Api.Modules.Palworld.TierList.Application.Data;

public sealed record TierEntryData(string? Tier, string? Tribe);

// Une source de classement (palworld.gg…) et ses catégories, dans l'ordre du fichier.
public sealed record TierListSourceData(string? Source, List<KeyValuePair<string, List<TierEntryData>>> Categories);

public sealed record PalTierRankingRecord(long PalId, string Category, string Source, string Tier);

public sealed record TierListSyncReport(int Imported, int Unmatched);
