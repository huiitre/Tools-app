using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Bourse.Accounts.Application.Usecases;
using Tools.Api.Modules.Bourse.Accounts.Application.Views;
using Tools.Api.Modules.Bourse.Analysis.Application.Usecases;
using Tools.Api.Modules.Bourse.Analysis.Application.Views;

namespace Tools.Api.Modules.Bourse.Accounts.Api;

// Comptes titres de l'appelant, leurs opérations et leur synthèse.
[ApiController]
[Route("bourse/accounts")]
public class BourseAccountsController : ControllerBase
{
    [HttpGet]
    public Task<List<AccountView>> List([FromServices] ListMyAccountsUseCase useCase) => useCase.Execute();

    [HttpPost]
    public async Task<IActionResult> Create([FromServices] CreateAccountUseCase useCase, CreateAccountRequest request)
    {
        var account = await useCase.Execute(new CreateAccountCommand(request.Broker, request.Kind, request.Label, request.OpenedOn));
        return StatusCode(StatusCodes.Status201Created, account);
    }

    [HttpDelete("{accountId:long}")]
    public async Task<IActionResult> Delete([FromServices] DeleteAccountUseCase useCase, [FromRoute] long accountId)
    {
        await useCase.Execute(accountId);
        return NoContent();
    }

    [HttpGet("{accountId:long}/operations")]
    public Task<List<OperationView>> Operations([FromServices] ListAccountOperationsUseCase useCase, [FromRoute] long accountId) =>
        useCase.Execute(accountId);

    [HttpGet("{accountId:long}/summary")]
    public Task<AccountSummaryView> Summary([FromServices] GetAccountSummaryUseCase useCase, [FromRoute] long accountId) =>
        useCase.Execute(accountId);

    public sealed record CreateAccountRequest(string? Broker, string? Kind, string? Label, DateOnly? OpenedOn);
}
