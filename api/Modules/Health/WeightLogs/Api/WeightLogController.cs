using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Health.WeightLogs.Application.Commands;
using Tools.Api.Modules.Health.WeightLogs.Application.Usecases;
using Tools.Api.Modules.Health.WeightLogs.Application.Views;

namespace Tools.Api.Modules.Health.WeightLogs.Api;

// Pesées de l'appelant.
[ApiController]
[Route("weight-logs")]
public class WeightLogController : ControllerBase
{
    [HttpGet]
    public Task<List<WeightLogView>> List(
        [FromServices] ListMyWeightLogsUseCase listMyWeightLogsUseCase
    )
    {
        return listMyWeightLogsUseCase.Execute();
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] CreateWeightLogUseCase createWeightLogUseCase,
        WeightLogRequest request
    )
    {
        await createWeightLogUseCase.Execute(new CreateWeightLogCommand(
            request.Weight, request.LogDate, request.Notes));

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPatch("{weightLogId:long}")]
    public async Task<IActionResult> Update(
        [FromServices] UpdateWeightLogUseCase updateWeightLogUseCase,
        [FromRoute] long weightLogId,
        WeightLogRequest request
    )
    {
        await updateWeightLogUseCase.Execute(new UpdateWeightLogCommand(
            weightLogId, request.Weight, request.LogDate, request.Notes));

        return NoContent();
    }

    [HttpDelete("{weightLogId:long}")]
    public async Task<IActionResult> Delete(
        [FromServices] DeleteWeightLogUseCase deleteWeightLogUseCase,
        [FromRoute] long weightLogId
    )
    {
        await deleteWeightLogUseCase.Execute(weightLogId);

        return NoContent();
    }

    // Une date sans fuseau est lue dans le fuseau du serveur, comme l'ancienne API Java.
    public sealed record WeightLogRequest(decimal? Weight, DateTimeOffset? LogDate, string? Notes);
}
