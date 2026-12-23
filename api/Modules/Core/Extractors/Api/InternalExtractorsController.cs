using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Application.Usecases;

namespace Tools.Api.Modules.Core.Extractors.Api;

// Lancement manuel d'un extracteur ; la tâche planifiée fait la même chose chaque jour. TECH ou clé d'API core.extractors:run : contrôle dans le use case.
[ApiController]
[Route("internal/extractors")]
public sealed class InternalExtractorsController : ControllerBase
{
    [HttpPost("{code}/run")]
    public Task<ExtractionReport> Run(
        string code,
        [FromQuery] bool force,
        [FromServices] RunExtractorUseCase runExtractorUseCase)
    {
        return runExtractorUseCase.Execute(code, force);
    }
}
