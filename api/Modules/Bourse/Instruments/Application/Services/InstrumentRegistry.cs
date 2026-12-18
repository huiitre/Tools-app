using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;
using Tools.Api.Modules.Core.Common.Application.Ports;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Services;

// Retrouve un instrument par son ISIN, ou le crée d'après la source des cours.
public sealed class InstrumentRegistry(
    IInstrumentRepository instrumentRepository,
    IMarketDataProvider marketDataProvider,
    ITransactionManager transactionManager)
{
    public async Task<Instrument> FindOrCreate(string isin, CancellationToken cancellationToken)
    {
        var normalized = Isin.Normalize(isin);

        var existing = await instrumentRepository.FindByIsin(normalized);
        if (existing is not null) return existing;

        var market = await marketDataProvider.FindByIsin(normalized, cancellationToken)
            ?? throw BourseErrors.IsinUnknown(normalized);

        var instrument = Instrument.Create(normalized, market.Ticker, market.Name, market.Currency);

        await using var transaction = await transactionManager.BeginAsync();
        var id = await instrumentRepository.Create(instrument);
        await transaction.CommitAsync();

        return Instrument.Rehydrate(id, instrument.Isin, instrument.Ticker, instrument.Name, instrument.Currency);
    }
}
