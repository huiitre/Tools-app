using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Usecases;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Api;

[ApiController]
[Route("elite-dangerous/eddn")]
public sealed class EddnController : ControllerBase
{
    [HttpGet("activity")]
    public EddnActivityView GetActivity([FromServices] GetEddnActivityUseCase getEddnActivityUseCase) => getEddnActivityUseCase.Execute();

    [HttpGet("status")]
    public EddnStatusView GetStatus([FromServices] GetEddnStatusUseCase getEddnStatusUseCase) => getEddnStatusUseCase.Execute();
}
