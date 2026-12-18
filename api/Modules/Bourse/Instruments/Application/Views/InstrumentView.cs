using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Application.Views;

public sealed record InstrumentView(
    long Id,
    string Isin,
    string Ticker,
    string Name,
    string Currency,
    decimal? LastClose,
    DateOnly? LastCloseDate,
    DateOnly? HistoryFrom)
{
    public static InstrumentView From(Instrument instrument, PriceRange? range) => new(
        instrument.Id!.Value,
        instrument.Isin,
        instrument.Ticker,
        instrument.Name,
        instrument.Currency,
        range?.LastClose,
        range?.LastDate,
        range?.FirstDate);
}
