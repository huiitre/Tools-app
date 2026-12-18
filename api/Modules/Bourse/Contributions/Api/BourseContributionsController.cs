using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Bourse.Contributions.Application.Usecases;
using Tools.Api.Modules.Bourse.Contributions.Application.Views;
using Tools.Api.Modules.Bourse.Contributions.Domain;

namespace Tools.Api.Modules.Bourse.Contributions.Api;

// Versements mensuels prévus par l'appelant, repris par la prévision.
[ApiController]
[Route("bourse/contributions")]
public class BourseContributionsController : ControllerBase
{
    [HttpGet]
    public Task<List<MonthlyContributionView>> List([FromServices] ListMyMonthlyContributionsUseCase useCase) => useCase.Execute();

    [HttpPut]
    public Task<List<MonthlyContributionView>> Save([FromServices] SaveMyMonthlyContributionsUseCase useCase, SaveContributionsRequest request) =>
        useCase.Execute(request.Contributions?.Select(c => new MonthlyContribution(c.InstrumentId, c.MonthlyAmount)).ToList());

    public sealed record SaveContributionsRequest(List<ContributionRequest>? Contributions);

    public sealed record ContributionRequest(long InstrumentId, decimal MonthlyAmount);
}
