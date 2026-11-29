using Tools.Api.Modules.Palworld.TierList.Application.Data;

namespace Tools.Api.Modules.Palworld.TierList.Application.Ports;

public interface ITierListDataProvider
{
    Task<List<TierListSourceData>> FetchAll();
}

public interface IPalTierRankingRepository
{
    // Remplace tout le classement : à appeler dans la transaction du use case.
    Task ReplaceAll(IReadOnlyList<PalTierRankingRecord> rows);

    Task<List<PalTierRankingRecord>> FindAll();
}
