using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Services;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Analysis.Application.Views;
using Tools.Api.Modules.Bourse.Analysis.Domain;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Contributions.Domain;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Domain;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Application.Usecases;

// Point de départ : les titres d'un compte à leur valeur du jour, et/ou des sommes saisies.
public sealed record SimulatePlanCommand(
    long? AccountId,
    IReadOnlyList<ProjectionAllocation>? Initial,
    IReadOnlyList<MonthlyContribution>? Monthly);

// « Avec ce que j'ai et X € par mois sur tels titres, combien dans les années à venir ? », comparé
// aux livrets alimentés de la même façon.
public sealed class SimulatePlanUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    OperationAmountsCipher amountsCipher,
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository,
    ISavingsRepository savingsRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    private const int Months = 120;

    public async Task<PlanProjectionView> Execute(SimulatePlanCommand command)
    {
        var initial = command.Initial ?? [];
        var monthly = command.Monthly ?? [];
        MonthlyContribution.Validate(monthly);
        if (initial.Count > MonthlyContribution.MaxLines || initial.Any(a => a.Amount <= 0 || a.Amount > 100_000_000m))
            throw AppException.Validation("BOURSE_PROJECTION_AMOUNT_INVALID", "Chaque montant doit être positif.");

        // Seuls les instruments suivis peuvent être saisis ; ceux du compte viennent de ses opérations.
        var followed = (await instrumentRepository.FindFollowedByUserId(CurrentUser.UserId)).ToDictionary(i => i.Id!.Value);
        if (initial.Select(a => a.InstrumentId).Concat(monthly.Select(c => c.InstrumentId)).Any(id => !followed.ContainsKey(id)))
            throw BourseErrors.InstrumentNotFollowed();

        var instrumentIds = initial.Select(a => a.InstrumentId).Concat(monthly.Select(c => c.InstrumentId)).ToList();
        var holdings = new Dictionary<long, decimal>();
        if (command.AccountId is { } accountId)
        {
            _ = await accountRepository.FindByIdAndUserId(accountId, CurrentUser.UserId) ?? throw BourseErrors.AccountNotFound();
            var operations = (await operationRepository.FindAllByAccountId(accountId)).Select(amountsCipher.Decrypt).ToList();
            foreach (var group in operations.GroupBy(o => o.InstrumentId))
                holdings[group.Key] = group.Sum(o => o.Type == OperationType.Buy ? o.Amounts.Quantity : -o.Amounts.Quantity);
            instrumentIds.AddRange(holdings.Keys);
        }

        instrumentIds = instrumentIds.Distinct().ToList();
        var instruments = (await instrumentRepository.FindByIds(instrumentIds)).ToDictionary(i => i.Id!.Value);
        var prices = await priceRepository.FindByInstrumentIds(instrumentIds);

        var lines = instrumentIds
            .Select(id =>
            {
                var history = prices.GetValueOrDefault(id) ?? [];
                var lastClose = history.Count == 0 ? (decimal?)null : history.MaxBy(p => p.Date)!.Close;
                // Titre du compte sans aucun cours : pas de valeur du jour, il est ignoré.
                var held = holdings.TryGetValue(id, out var quantity) && lastClose is not null ? Math.Round(quantity * lastClose.Value, 2) : 0m;
                return new
                {
                    Id = id,
                    Model = ProjectionModel.FromPrices(history),
                    LastClose = lastClose,
                    Initial = held + initial.Where(a => a.InstrumentId == id).Sum(a => a.Amount),
                    Monthly = monthly.Where(c => c.InstrumentId == id).Sum(c => c.Amount)
                };
            })
            .Where(l => l.Initial > 0 || l.Monthly > 0)
            .ToList();

        if (lines.Count == 0)
            throw AppException.Validation("BOURSE_PROJECTION_EMPTY", "Indiquez une somme de départ, un compte ou un versement mensuel.");

        var points = PlanSimulator.Simulate(lines.Select(l => new PlanLine(l.Model, l.Initial, l.Monthly)).ToList(), Months);
        var initialSum = lines.Sum(l => l.Initial);
        var monthlySum = lines.Sum(l => l.Monthly);
        var today = BourseCalendar.Today();
        var products = await savingsRepository.FindAllProducts();

        var instrumentViews = lines
            .Select(l =>
            {
                var instrument = instruments[l.Id];
                // Chaque titre simulé seul avec ses propres montants, pour les comparer entre eux.
                var alone = PlanSimulator.Simulate([new PlanLine(l.Model, l.Initial, l.Monthly)], Months);
                return new PlanInstrumentView(new InstrumentRefView(l.Id, instrument.Isin, instrument.Name), l.Initial, l.Monthly, l.LastClose,
                    l.Model?.HistoryFrom, l.Model is null ? null : Math.Round(l.Model.HistoryYears, 1), l.Model?.IsReliable ?? false,
                    l.Model?.MedianAnnualReturn, l.Model?.AnnualVolatility,
                    ProjectInvestmentUseCase.Horizons.Select(y => alone[y * 12].Median).ToList());
            })
            .OrderBy(v => v.Instrument.Name)
            .ToList();

        var scenarios = ProjectInvestmentUseCase.Horizons
            .Select(y => points[y * 12])
            .Select(p => new PlanScenarioView(p.Month / 12, p.Invested, p.Pessimistic, p.Median, p.Optimistic))
            .ToList();

        var savings = products
            .Select(p =>
            {
                var rate = p.CurrentRate(today);
                return new PlanSavingsView(p.Code, p.Name, rate, ProjectInvestmentUseCase.Horizons
                    .Select(y => SavingsSimulator.ProjectMonthly(initialSum, monthlySum, rate, y * 12)).ToList());
            })
            .ToList();

        return new PlanProjectionView(initialSum, monthlySum, instrumentViews, scenarios, savings, Chart(points, products, initialSum, monthlySum, today));
    }

    private static ChartView Chart(IReadOnlyList<PlanPoint> points, IReadOnlyList<SavingsProduct> products,
        decimal initial, decimal monthly, DateOnly today)
    {
        var series = new List<ChartSeriesView>
        {
            new("invested", "Versé", "invested", points.Select(p => (decimal?)p.Invested).ToList()),
            new("pessimistic", "Pessimiste", "projection", points.Select(p => (decimal?)p.Pessimistic).ToList()),
            new("median", "Médian", "projection", points.Select(p => (decimal?)p.Median).ToList()),
            new("optimistic", "Optimiste", "projection", points.Select(p => (decimal?)p.Optimistic).ToList())
        };

        series.AddRange(products.Select(p =>
        {
            var rate = p.CurrentRate(today);
            return new ChartSeriesView($"savings:{p.Code}", p.Name, "savings",
                points.Select(point => (decimal?)SavingsSimulator.ProjectMonthly(initial, monthly, rate, point.Month)).ToList());
        }));

        return new ChartView(points.Select(p => today.AddMonths(p.Month)).ToList(), series);
    }
}
