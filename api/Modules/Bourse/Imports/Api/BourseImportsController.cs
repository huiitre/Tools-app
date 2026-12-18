using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Bourse.Imports.Application.Usecases;
using Tools.Api.Modules.Bourse.Imports.Application.Views;
using Tools.Api.Modules.Bourse.Instruments.Application.Views;

namespace Tools.Api.Modules.Bourse.Imports.Api;

// Import des relevés de courtier. Le fichier arrive en multipart, champ `File`.
[ApiController]
[Route("bourse")]
public class BourseImportsController : ControllerBase
{
    [HttpGet("brokers")]
    public List<BrokerView> Brokers([FromServices] ListBrokersUseCase useCase) => useCase.Execute();

    [HttpPost("accounts/{accountId:long}/imports/preview")]
    [RequestSizeLimit(StatementAnalyzer.MaxFileSizeInBytes + 64 * 1024)]
    public async Task<ImportPreviewView> Preview(
        [FromServices] PreviewImportUseCase useCase,
        [FromRoute] long accountId,
        [FromForm] StatementFileRequest request) =>
        await useCase.Execute(accountId, await Read(request.File));

    [HttpPost("accounts/{accountId:long}/imports")]
    [RequestSizeLimit(StatementAnalyzer.MaxFileSizeInBytes + 64 * 1024)]
    public async Task<IActionResult> Import(
        [FromServices] ImportStatementUseCase useCase,
        [FromRoute] long accountId,
        [FromForm] StatementFileRequest request)
    {
        var result = await useCase.Execute(accountId, await Read(request.File));
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("accounts/{accountId:long}/imports")]
    public Task<List<ImportView>> Imports([FromServices] ListAccountImportsUseCase useCase, [FromRoute] long accountId) =>
        useCase.Execute(accountId);

    [HttpPut("label-mappings")]
    public Task<InstrumentView> MapLabel(
        [FromServices] MapStatementLabelUseCase useCase,
        MapLabelRequest request,
        CancellationToken cancellationToken) =>
        useCase.Execute(new MapStatementLabelCommand(request.Broker, request.Label, request.Isin), cancellationToken);

    private static async Task<byte[]> Read(IFormFile file)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content);
        return content.ToArray();
    }

    public sealed record StatementFileRequest([Required] IFormFile File);

    public sealed record MapLabelRequest([Required] string Broker, [Required] string Label, [Required] string Isin);
}
