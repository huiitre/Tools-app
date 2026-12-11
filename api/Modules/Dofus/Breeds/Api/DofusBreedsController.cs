using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Dofus.Breeds.Application.Usecases;
using Tools.Api.Modules.Dofus.Breeds.Application.Views;

namespace Tools.Api.Modules.Dofus.Breeds.Api;

// Classes jouables, proposées à l'ajout d'une classe dans un atelier.
[ApiController]
[Route("dofus/workshop/breeds")]
public class DofusBreedsController : ControllerBase
{
    [HttpGet]
    public Task<List<BreedView>> List(
        [FromServices] ListBreedsUseCase listBreedsUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId
    )
    {
        return listBreedsUseCase.Execute(gameVersionId);
    }
}
