using Tools.Api.Modules.Bourse.Accounts.Application.Views;
using Tools.Api.Modules.Bourse.Analysis.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Application.Views;

public sealed record PerformanceView(
    decimal Invested,
    decimal Proceeds,
    decimal Fees,
    decimal? Value,
    decimal? Gain,
    double? GainRate,
    double? AnnualizedReturn)
{
    public static PerformanceView From(Performance p) =>
        new(p.Invested, p.Proceeds, p.Fees, p.Value, p.Gain, p.GainRate, p.AnnualizedReturn);
}

public sealed record InstrumentRefView(long Id, string Isin, string Name);

public sealed record HoldingView(
    InstrumentRefView Instrument,
    decimal Quantity,
    decimal? LastClose,
    DateOnly? LastCloseDate,
    PerformanceView Performance);

public sealed record LotView(
    long OperationId,
    InstrumentRefView Instrument,
    DateOnly Date,
    decimal Quantity,
    decimal Price,
    PerformanceView Performance);

// Les mêmes versements, aux mêmes dates, placés ailleurs.
public sealed record SavingsComparisonView(string Code, string Name, decimal CurrentRate, PerformanceView Performance);

// Performance null : l'instrument n'a pas de cours à la date du premier versement.
public sealed record InstrumentComparisonView(InstrumentRefView Instrument, DateOnly? HistoryFrom, PerformanceView? Performance);

public sealed record TaxView(
    DateOnly FiveYearsOn,
    bool FiveYearsReached,
    decimal TaxNow,
    decimal NetIfSoldNow,
    decimal TaxAfterFiveYears,
    decimal NetIfSoldAfterFiveYears)
{
    public static TaxView From(TaxEstimate t) =>
        new(t.FiveYearsOn, t.FiveYearsReached, t.TaxNow, t.NetIfSoldNow, t.TaxAfterFiveYears, t.NetIfSoldAfterFiveYears);
}

// Courbe d'un graphique : une valeur par date de `ChartView.Dates`, null quand elle n'existe pas encore.
public sealed record ChartSeriesView(string Key, string Label, string Kind, List<decimal?> Values);

public sealed record ChartView(List<DateOnly> Dates, List<ChartSeriesView> Series);

public sealed record AccountSummaryView(
    AccountView Account,
    DateOnly AsOf,
    PerformanceView Total,
    List<HoldingView> Holdings,
    List<LotView> Lots,
    List<SavingsComparisonView> Savings,
    List<InstrumentComparisonView> Alternatives,
    TaxView? Tax,
    ChartView Chart);

public sealed record ProjectionScenarioView(int Years, decimal Pessimistic, decimal Median, decimal Optimistic);

public sealed record InstrumentProjectionView(
    InstrumentRefView Instrument,
    decimal Amount,
    DateOnly? HistoryFrom,
    double? HistoryYears,
    bool Reliable,
    double? MedianAnnualReturn,
    double? AnnualVolatility,
    List<ProjectionScenarioView> Scenarios);

public sealed record SavingsProjectionView(string Code, string Name, decimal CurrentRate, List<ProjectionScenarioView> Scenarios);

public sealed record ProjectionView(
    decimal TotalAmount,
    List<int> Horizons,
    List<InstrumentProjectionView> Instruments,
    List<SavingsProjectionView> Savings);

public sealed record PlanInstrumentView(
    InstrumentRefView Instrument,
    decimal Initial,
    decimal Monthly,
    decimal? LastClose,
    DateOnly? HistoryFrom,
    double? HistoryYears,
    bool Reliable,
    double? MedianAnnualReturn,
    double? AnnualVolatility,
    List<decimal> Medians);

public sealed record PlanScenarioView(int Years, decimal Invested, decimal Pessimistic, decimal Median, decimal Optimistic);

public sealed record PlanSavingsView(string Code, string Name, decimal CurrentRate, List<decimal> Values);

public sealed record PlanProjectionView(
    decimal Initial,
    decimal Monthly,
    List<PlanInstrumentView> Instruments,
    List<PlanScenarioView> Scenarios,
    List<PlanSavingsView> Savings,
    ChartView Chart);
