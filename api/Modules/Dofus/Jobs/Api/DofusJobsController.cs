using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Dofus.Jobs.Application.Usecases;
using Tools.Api.Modules.Dofus.Jobs.Application.Views;

namespace Tools.Api.Modules.Dofus.Jobs.Api;

// Métiers, proposés à l'ajout d'un métier dans un atelier.
[ApiController]
[Route("dofus/workshop/jobs")]
public class DofusJobsController : ControllerBase
{
    [HttpGet]
    public Task<List<JobView>> List(
        [FromServices] ListJobsUseCase listJobsUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId
    )
    {
        return listJobsUseCase.Execute(gameVersionId);
    }
}
