using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Ports;

public sealed record MarketInstrument(string Ticker, string Name, string Currency);

// Source des cours. Une seule implémentation (Yahoo Finance) : en changer ne touche que l'infrastructure.
public interface IMarketDataProvider
{
    // Null si la source ne connaît pas cet ISIN.
    Task<MarketInstrument?> FindByIsin(string isin, CancellationToken cancellationToken);

    // Clôtures quotidiennes depuis `from` inclus. Le cours du jour, s'il existe, est le dernier prix connu.
    Task<List<DailyPrice>> GetDailyCloses(string ticker, DateOnly from, CancellationToken cancellationToken);
}
