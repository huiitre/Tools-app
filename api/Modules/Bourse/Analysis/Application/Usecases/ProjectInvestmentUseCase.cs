using Tools.Api.Modules.Bourse.Analysis.Application.Views;
using Tools.Api.Modules.Bourse.Analysis.Domain;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Domain;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Application.Usecases;

public sealed record ProjectionAllocation(long InstrumentId, decimal Amount);

// « Si je place X € sur tel et tel instrument, combien dans 1, 2, 3, 5, 10 ans ? », comparé aux
// livrets au taux actuel pour la somme totale.
public sealed class ProjectInvestmentUseCase(
    UseCaseAuthorizer authorizer,
    IInstrumentRepository instrumentRepository,
    IInstrumentPriceRepository priceRepository,
    ISavingsRepository savingsRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public static readonly IReadOnlyList<int> Horizons = [1, 2, 3, 5, 10];
    private const int MaxAllocations = 10;

    public async Task<ProjectionView> Execute(IReadOnlyList<ProjectionAllocation>? allocations)
    {
        if (allocations is null || allocations.Count == 0)
            throw AppException.Validation("BOURSE_PROJECTION_EMPTY", "Indiquez au moins un instrument et un montant.");
        if (allocations.Count > MaxAllocations)
            throw AppException.Validation("BOURSE_PROJECTION_TOO_MANY", $"{MaxAllocations} instruments au plus.");
        if (allocations.Any(a => a.Amount <= 0 || a.Amount > 100_000_000m))
            throw AppException.Validation("BOURSE_PROJECTION_AMOUNT_INVALID", "Chaque montant doit être positif.");

        // Seuls les instruments suivis par l'appelant peuvent être projetés.
        var followed = (await instrumentRepository.FindFollowedByUserId(CurrentUser.UserId)).ToDictionary(i => i.Id!.Value);
        if (allocations.Any(a => !followed.ContainsKey(a.InstrumentId)))
            throw BourseErrors.InstrumentNotFollowed();

        var prices = await priceRepository.FindByInstrumentIds(allocations.Select(a => a.InstrumentId).Distinct().ToList());

        var instruments = allocations
            .Select(a =>
            {
                var instrument = followed[a.InstrumentId];
                var model = ProjectionModel.FromPrices(prices.GetValueOrDefault(a.InstrumentId) ?? []);
                var reference = new InstrumentRefView(instrument.Id!.Value, instrument.Isin, instrument.Name);

                return model is null
                    ? new InstrumentProjectionView(reference, a.Amount, null, null, false, null, null, [])
                    : new InstrumentProjectionView(reference, a.Amount, model.HistoryFrom, Math.Round(model.HistoryYears, 1),
                        model.IsReliable, model.MedianAnnualReturn, model.AnnualVolatility,
                        Horizons.Select(y => model.Project(a.Amount, y))
                            .Select(s => new ProjectionScenarioView(s.Years, s.Pessimistic, s.Median, s.Optimistic)).ToList());
            })
            .ToList();

        var totalAmount = allocations.Sum(a => a.Amount);
        var today = BourseCalendar.Today();

        // Un livret ne baisse pas : les trois scénarios sont identiques.
        var savings = (await savingsRepository.FindAllProducts())
            .Select(p =>
            {
                var rate = p.CurrentRate(today);
                return new SavingsProjectionView(p.Code, p.Name, rate, Horizons
                    .Select(y => SavingsSimulator.Project(totalAmount, rate, y))
                    .Select((value, index) => new ProjectionScenarioView(Horizons[index], value, value, value)).ToList());
            })
            .ToList();

        return new ProjectionView(totalAmount, Horizons.ToList(), instruments, savings);
    }
}
