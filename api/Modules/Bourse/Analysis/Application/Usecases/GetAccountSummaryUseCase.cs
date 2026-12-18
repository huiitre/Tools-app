using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Services;
using Tools.Api.Modules.Bourse.Accounts.Application.Views;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Analysis.Application.Views;
using Tools.Api.Modules.Bourse.Analysis.Domain;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Common.Domain;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;
using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Domain;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Application.Usecases;

// Tout ce que le site du courtier n'affiche pas : gain et rendement annualisé par titre et par achat,
// les mêmes versements sur les livrets et sur les autres instruments suivis, fiscalité du PEA,
// et l'évolution de tout cela dans le temps.
public sealed class GetAccountSummaryUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository,
    ISavingsRepository savingsRepository,
    OperationAmountsCipher amountsCipher
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    // Un point par semaine suffit à lire une tendance sur plusieurs années.
    private const int ChartStepDays = 7;

    public async Task<AccountSummaryView> Execute(long accountId)
    {
        var account = await accountRepository.FindByIdAndUserId(accountId, CurrentUser.UserId)
            ?? throw BourseErrors.AccountNotFound();

        var today = BourseCalendar.Today();
        var operations = (await operationRepository.FindAllByAccountId(accountId)).Select(amountsCipher.Decrypt).ToList();

        var heldIds = operations.Select(o => o.InstrumentId).Distinct().ToList();
        var followed = await instrumentRepository.FindFollowedByUserId(CurrentUser.UserId);
        var alternatives = followed.Where(i => !heldIds.Contains(i.Id!.Value)).ToList();

        var instruments = (await instrumentRepository.FindByIds(heldIds)).Concat(alternatives).ToDictionary(i => i.Id!.Value);
        var prices = (await priceRepository.FindByInstrumentIds(instruments.Keys.ToList()))
            .ToDictionary(e => e.Key, e => new PriceHistory(e.Value));
        PriceHistory PricesOf(long id) => prices.GetValueOrDefault(id) ?? new PriceHistory([]);

        var holdings = operations
            .GroupBy(o => o.InstrumentId)
            .Select(g => PortfolioValuation.Holding(g.Key, g.ToList(), PricesOf(g.Key), today))
            .ToList();

        var lots = operations
            .Where(o => o.Type == OperationType.Buy)
            .OrderBy(o => o.Date)
            .Select(o => PortfolioValuation.Lot(o, PricesOf(o.InstrumentId), today))
            .ToList();

        var total = Total(operations, holdings, today);
        var deposits = PortfolioValuation.Deposits(operations);
        var products = await savingsRepository.FindAllProducts();

        var savings = products
            .Select(p => new SavingsComparisonView(p.Code, p.Name, p.CurrentRate(today), PerformanceView.From(
                SavingsPerformance(p, operations, deposits, today))))
            .ToList();

        var alternativeViews = alternatives
            .Select(i => new InstrumentComparisonView(
                Ref(i),
                PricesOf(i.Id!.Value).First?.Date,
                operations.Count == 0 ? null
                    : PortfolioValuation.Alternative(operations, PricesOf(i.Id.Value), today) is { } p ? PerformanceView.From(p) : null))
            .ToList();

        var tax = account.Kind == AccountKind.Pea && total.Value is not null
            ? TaxView.From(PeaTaxation.Estimate(account.OpenedOn, total.Value.Value, total.Gain ?? 0m, today))
            : null;

        return new AccountSummaryView(
            AccountView.From(account),
            today,
            PerformanceView.From(total),
            holdings.Select(h => new HoldingView(Ref(instruments[h.InstrumentId]), h.Quantity, h.LastClose, h.LastCloseDate,
                PerformanceView.From(h.Performance))).ToList(),
            lots.Select(l => new LotView(l.OperationId, Ref(instruments[l.InstrumentId]), l.Date, l.Quantity, l.Price,
                PerformanceView.From(l.Performance))).ToList(),
            savings,
            alternativeViews,
            tax,
            Chart(operations, prices, products, deposits, alternatives, today));
    }

    private static Performance Total(IReadOnlyList<Operation> operations, IReadOnlyList<HoldingValuation> holdings, DateOnly today)
    {
        var invested = operations.Where(o => o.Type == OperationType.Buy).Sum(o => o.Amounts.NetAmount);
        var proceeds = operations.Where(o => o.Type == OperationType.Sell).Sum(o => o.Amounts.NetAmount);
        var fees = operations.Sum(o => o.Amounts.Fees);

        // Valeur inconnue dès qu'un titre détenu n'a aucun cours.
        var value = holdings.Any(h => h.Performance.Value is null) ? (decimal?)null : holdings.Sum(h => h.Performance.Value!.Value);
        if (value is null) return new Performance(invested, proceeds, fees, null, null, null, null);

        var gain = value.Value + proceeds - invested;
        return new Performance(invested, proceeds, fees, value, gain,
            invested > 0 ? (double)(gain / invested) : null,
            PortfolioValuation.AnnualizedReturn(PortfolioValuation.Cashflows(operations), value.Value, today));
    }

    private static Performance SavingsPerformance(SavingsProduct product, IReadOnlyList<Operation> operations,
        IReadOnlyList<Cashflow> deposits, DateOnly today)
    {
        var invested = operations.Where(o => o.Type == OperationType.Buy).Sum(o => o.Amounts.NetAmount);
        var proceeds = operations.Where(o => o.Type == OperationType.Sell).Sum(o => o.Amounts.NetAmount);
        var value = SavingsSimulator.ValueAt(product, deposits, today);
        var gain = value + proceeds - invested;

        return new Performance(invested, proceeds, 0m, value, gain,
            invested > 0 ? (double)(gain / invested) : null,
            PortfolioValuation.AnnualizedReturn(PortfolioValuation.Cashflows(operations), value, today));
    }

    private static ChartView Chart(
        IReadOnlyList<Operation> operations,
        IReadOnlyDictionary<long, PriceHistory> prices,
        IReadOnlyList<SavingsProduct> products,
        IReadOnlyList<Cashflow> deposits,
        IReadOnlyList<Instrument> alternatives,
        DateOnly today)
    {
        if (operations.Count == 0) return new ChartView([], []);

        var dates = new List<DateOnly>();
        for (var date = operations.Min(o => o.Date); date < today; date = date.AddDays(ChartStepDays)) dates.Add(date);
        dates.Add(today);

        var series = new List<ChartSeriesView>
        {
            new("invested", "Versé", "invested",
                dates.Select(d => (decimal?)deposits.Where(c => c.Date <= d).Sum(c => c.Amount)).ToList()),
            new("portfolio", "Portefeuille", "portfolio",
                dates.Select(d => (decimal?)PortfolioValuation.ValueAt(operations, prices, d)).ToList())
        };

        series.AddRange(products.Select(p => new ChartSeriesView($"savings:{p.Code}", p.Name, "savings",
            dates.Select(d => (decimal?)SavingsSimulator.ValueAt(p, deposits, d)).ToList())));

        series.AddRange(alternatives.Select(i => new ChartSeriesView($"instrument:{i.Id}", i.Name, "instrument",
            dates.Select(d => prices.TryGetValue(i.Id!.Value, out var history)
                ? PortfolioValuation.AlternativeValueAt(operations, history, d)
                : null).ToList())));

        return new ChartView(dates, series);
    }

    private static InstrumentRefView Ref(Instrument instrument) => new(instrument.Id!.Value, instrument.Isin, instrument.Name);
}
