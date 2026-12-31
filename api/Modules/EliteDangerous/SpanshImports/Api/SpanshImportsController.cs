using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Api;

[ApiController]
[Route("elite-dangerous/spansh-imports")]
public sealed class SpanshImportsController : ControllerBase
{
    [HttpGet("latest")]
    public Task<SpanshImportView?> GetLatest([FromServices] GetLatestSpanshImportUseCase getLatestSpanshImportUseCase) =>
        getLatestSpanshImportUseCase.Execute();

    [HttpPost]
    public async Task<ActionResult<SpanshImportView>> Start(
        StartSpanshImportRequest request,
        [FromServices] StartSpanshImportUseCase startSpanshImportUseCase) =>
        Accepted(await startSpanshImportUseCase.Execute(request.MaxAgeDays));

    [HttpDelete("current")]
    public IActionResult Cancel([FromServices] CancelSpanshImportUseCase cancelSpanshImportUseCase)
    {
        cancelSpanshImportUseCase.Execute();
        return NoContent();
    }
}

// MaxAgeDays : 0 pour tout importer.
public sealed record StartSpanshImportRequest(int MaxAgeDays);
