using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Bourse.Analysis.Application.Usecases;
using Tools.Api.Modules.Bourse.Analysis.Application.Views;
using Tools.Api.Modules.Bourse.Contributions.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Api;

[ApiController]
[Route("bourse/projection")]
public class BourseProjectionController : ControllerBase
{
    [HttpPost]
    public Task<ProjectionView> Project([FromServices] ProjectInvestmentUseCase useCase, ProjectionRequest request) =>
        useCase.Execute(request.Allocations?.Select(a => new ProjectionAllocation(a.InstrumentId, a.Amount)).ToList());

    [HttpPost("plan")]
    public Task<PlanProjectionView> Plan([FromServices] SimulatePlanUseCase useCase, PlanRequest request) =>
        useCase.Execute(new SimulatePlanCommand(
            request.AccountId,
            request.Initial?.Select(a => new ProjectionAllocation(a.InstrumentId, a.Amount)).ToList(),
            request.Monthly?.Select(c => new MonthlyContribution(c.InstrumentId, c.MonthlyAmount)).ToList()));

    public sealed record PlanRequest(long? AccountId, List<AllocationRequest>? Initial, List<MonthlyRequest>? Monthly);

    public sealed record MonthlyRequest(long InstrumentId, decimal MonthlyAmount);

    public sealed record ProjectionRequest(List<AllocationRequest>? Allocations);

    public sealed record AllocationRequest(long InstrumentId, decimal Amount);
}
