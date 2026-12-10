using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Usecases;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.ItemTypes.Api;

// Types d'objets de la version choisie : filtres du catalogue.
[ApiController]
[Route("dofus/item-types")]
public class DofusItemTypesController : ControllerBase
{
    [HttpGet]
    public Task<List<ItemTypeView>> List(
        [FromServices] ListItemTypesUseCase listItemTypesUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId
    )
    {
        return listItemTypesUseCase.Execute(gameVersionId);
    }
}
