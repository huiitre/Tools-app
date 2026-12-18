using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Ports;

public sealed record PriceRange(DateOnly FirstDate, DateOnly LastDate, decimal LastClose);

public interface IInstrumentPriceRepository
{
    Task<DateOnly?> FindLastDate(long instrumentId);
    Task<List<DailyPrice>> FindByInstrumentId(long instrumentId);
    Task<Dictionary<long, List<DailyPrice>>> FindByInstrumentIds(IReadOnlyCollection<long> instrumentIds);
    Task<Dictionary<long, PriceRange>> FindRanges(IReadOnlyCollection<long> instrumentIds);

    // Remplace le cours d'une date déjà connue : celui du jour évolue jusqu'à la clôture.
    Task Upsert(long instrumentId, IReadOnlyList<DailyPrice> prices);
}
