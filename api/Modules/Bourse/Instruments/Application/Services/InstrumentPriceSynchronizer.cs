using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;
using Tools.Api.Modules.Core.Common.Application.Ports;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Services;

// Complète les cours d'un instrument depuis le dernier connu, celui-ci compris : le cours du jour
// est réécrit à chaque passage jusqu'à la clôture. Sans aucun cours, tout l'historique est chargé.
// Sans utilisateur : appelé par la tâche planifiée comme par les use cases.
public sealed class InstrumentPriceSynchronizer(
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository,
    IMarketDataProvider marketDataProvider,
    ITransactionManager transactionManager,
    ILogger<InstrumentPriceSynchronizer> logger)
{
    private static readonly DateOnly EarliestHistory = new(1970, 1, 1);

    public async Task<int> Sync(Instrument instrument, CancellationToken cancellationToken)
    {
        var from = await priceRepository.FindLastDate(instrument.Id!.Value) ?? EarliestHistory;
        var prices = await marketDataProvider.GetDailyCloses(instrument.Ticker, from, cancellationToken);
        if (prices.Count == 0) return 0;

        await using var transaction = await transactionManager.BeginAsync();
        await priceRepository.Upsert(instrument.Id.Value, prices);
        await transaction.CommitAsync();

        return prices.Count;
    }

    // Échec journalisé sans être propagé : la tâche planifiée reprendra au passage suivant.
    public async Task TrySync(Instrument instrument, CancellationToken cancellationToken)
    {
        try
        {
            await Sync(instrument, cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(error, "Cours {Ticker} non chargés.", instrument.Ticker);
        }
    }

    // Un instrument en échec n'empêche pas les suivants.
    public async Task SyncAllInUse(CancellationToken cancellationToken)
    {
        var instruments = await instrumentRepository.FindAllInUse();

        foreach (var instrument in instruments)
        {
            try
            {
                var count = await Sync(instrument, cancellationToken);
                logger.LogInformation("Cours {Ticker} : {Count} clôture(s) écrite(s).", instrument.Ticker, count);
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Cours {Ticker} non mis à jour.", instrument.Ticker);
            }
        }
    }
}
