using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Common.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Domain;

public sealed record Performance(
    decimal Invested,
    decimal Proceeds,
    decimal Fees,
    decimal? Value,
    decimal? Gain,
    double? GainRate,
    double? AnnualizedReturn);

public sealed record HoldingValuation(
    long InstrumentId,
    decimal Quantity,
    decimal? LastClose,
    DateOnly? LastCloseDate,
    Performance Performance);

public sealed record LotValuation(
    long OperationId,
    long InstrumentId,
    DateOnly Date,
    decimal Quantity,
    decimal Price,
    Performance Performance);

// Valeur, gain et rendement annualisé d'opérations, à partir des cours de clôture.
public static class PortfolioValuation
{
    // Sous un mois de détention, un rendement annualisé n'a pas de sens (quelques jours de hausse
    // donneraient des centaines de %) : il n'est pas calculé.
    private const int MinimumDaysForAnnualizedReturn = 30;

    public static HoldingValuation Holding(long instrumentId, IReadOnlyList<Operation> operations, PriceHistory prices, DateOnly today)
    {
        var quantity = operations.Sum(o => o.Type == OperationType.Buy ? o.Amounts.Quantity : -o.Amounts.Quantity);
        var last = prices.Last;
        var value = last is null ? (decimal?)null : Math.Round(quantity * last.Close, 2);

        return new HoldingValuation(instrumentId, quantity, last?.Close, last?.Date, Measure(operations, value, today));
    }

    // Un achat évalué seul, comme s'il était encore détenu en entier.
    // shortcut: les ventes ne sont pas imputées aux achats (pas de FIFO), à faire quand une vente existera.
    public static LotValuation Lot(Operation buy, PriceHistory prices, DateOnly today)
    {
        var last = prices.Last;
        var value = last is null ? (decimal?)null : Math.Round(buy.Amounts.Quantity * last.Close, 2);

        return new LotValuation(buy.Id, buy.InstrumentId, buy.Date, buy.Amounts.Quantity, buy.Amounts.Price,
            Measure([buy], value, today));
    }

    // Les mêmes sommes, aux mêmes dates, placées sur un autre instrument (courtage ignoré).
    // Null si l'instrument n'a pas de cours à la date du premier versement.
    public static Performance? Alternative(IReadOnlyList<Operation> operations, PriceHistory other, DateOnly today)
    {
        var units = AlternativeUnitsAt(operations, other, today);
        var last = other.Last;
        if (units is null || last is null) return null;

        var flows = Cashflows(operations);
        var invested = operations.Where(o => o.Type == OperationType.Buy).Sum(o => o.Amounts.NetAmount);
        var proceeds = operations.Where(o => o.Type == OperationType.Sell).Sum(o => o.Amounts.NetAmount);
        var value = Math.Round(units.Value * last.Close, 2);

        return Build(invested, proceeds, 0m, value, flows, today);
    }

    public static decimal? AlternativeValueAt(IReadOnlyList<Operation> operations, PriceHistory other, DateOnly date)
    {
        var units = AlternativeUnitsAt(operations, other, date);
        var close = other.CloseOnOrBefore(date);
        return units is null || close is null ? null : Math.Round(units.Value * close.Value, 2);
    }

    // Valeur des titres détenus à une date. Sans cours connu, le prix d'achat sert de repli.
    public static decimal ValueAt(IReadOnlyList<Operation> operations, IReadOnlyDictionary<long, PriceHistory> prices, DateOnly date)
    {
        var total = 0m;
        foreach (var group in operations.Where(o => o.Date <= date).GroupBy(o => o.InstrumentId))
        {
            var quantity = group.Sum(o => o.Type == OperationType.Buy ? o.Amounts.Quantity : -o.Amounts.Quantity);
            var close = prices.TryGetValue(group.Key, out var history) ? history.CloseOnOrBefore(date) : null;
            total += quantity * (close ?? group.OrderBy(o => o.Date).Last().Amounts.Price);
        }

        return Math.Round(total, 2);
    }

    // Du point de vue de l'investisseur : achat = sortie d'argent, vente = entrée.
    public static List<Cashflow> Cashflows(IEnumerable<Operation> operations) =>
        operations.Select(o => new Cashflow(o.Date, o.Type == OperationType.Buy ? -o.Amounts.NetAmount : o.Amounts.NetAmount)).ToList();

    // Du point de vue d'un livret : achat = versement, vente = retrait.
    public static List<Cashflow> Deposits(IEnumerable<Operation> operations) =>
        Cashflows(operations).Select(c => c with { Amount = -c.Amount }).ToList();

    public static double? AnnualizedReturn(IReadOnlyList<Cashflow> flows, decimal finalValue, DateOnly today)
    {
        if (flows.Count == 0 || today.DayNumber - flows.Min(f => f.Date).DayNumber < MinimumDaysForAnnualizedReturn)
            return null;

        return Xirr.Compute([.. flows, new Cashflow(today, finalValue)]);
    }

    private static Performance Measure(IReadOnlyList<Operation> operations, decimal? value, DateOnly today)
    {
        var invested = operations.Where(o => o.Type == OperationType.Buy).Sum(o => o.Amounts.NetAmount);
        var proceeds = operations.Where(o => o.Type == OperationType.Sell).Sum(o => o.Amounts.NetAmount);
        var fees = operations.Sum(o => o.Amounts.Fees);

        return Build(invested, proceeds, fees, value, Cashflows(operations), today);
    }

    private static Performance Build(decimal invested, decimal proceeds, decimal fees, decimal? value,
        IReadOnlyList<Cashflow> flows, DateOnly today)
    {
        if (value is null) return new Performance(invested, proceeds, fees, null, null, null, null);

        var gain = value.Value + proceeds - invested;
        var gainRate = invested > 0 ? (double)(gain / invested) : (double?)null;

        return new Performance(invested, proceeds, fees, value, gain, gainRate, AnnualizedReturn(flows, value.Value, today));
    }

    private static decimal? AlternativeUnitsAt(IReadOnlyList<Operation> operations, PriceHistory other, DateOnly date)
    {
        var units = 0m;
        foreach (var operation in operations.Where(o => o.Date <= date).OrderBy(o => o.Date))
        {
            var close = other.CloseOnOrBefore(operation.Date);
            if (close is null) return null;

            units += (operation.Type == OperationType.Buy ? 1 : -1) * operation.Amounts.NetAmount / close.Value;
        }

        return units;
    }
}
