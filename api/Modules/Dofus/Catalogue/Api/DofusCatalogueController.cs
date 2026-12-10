using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Dofus.Catalogue.Application.Usecases;
using Tools.Api.Modules.Dofus.Catalogue.Application.Views;
using Tools.Api.Modules.Dofus.Items.Application.Views;

namespace Tools.Api.Modules.Dofus.Catalogue.Api;

// Catalogue des objets : la version vient du serveur choisi (X-Game-Serve-Id).
[ApiController]
[Route("dofus/catalogue")]
public class DofusCatalogueController : ControllerBase
{
    [HttpGet("search")]
    public Task<CatalogueSearchView> Search(
        [FromServices] SearchCatalogueUseCase searchCatalogueUseCase,
        [FromHeader(Name = DofusHeaders.GameServerId), BindRequired] int gameServerId,
        [FromQuery] string? q,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        [FromQuery] string? sort,
        [FromQuery] string? dir
    )
    {
        // ASC ou DESC en majuscules, comme l'énumération Java ; absent = ASC.
        var descending = dir switch
        {
            null or "" or "ASC" => false,
            "DESC" => true,
            _ => throw AppException.Validation("SORT_DIRECTION_INVALID", "Le sens de tri doit être ASC ou DESC"),
        };

        return searchCatalogueUseCase.Execute(gameServerId, q, page, pageSize, sort, descending);
    }

    [HttpGet("columns")]
    public List<CatalogueColumnView> Columns([FromServices] GetCatalogueColumnsUseCase getCatalogueColumnsUseCase)
    {
        return getCatalogueColumnsUseCase.Execute();
    }

    [HttpGet("item/{itemId}/recipe")]
    public Task<List<ItemView>> Recipe(
        [FromServices] GetCatalogueRecipeUseCase getCatalogueRecipeUseCase,
        [FromHeader(Name = DofusHeaders.GameServerId), BindRequired] int gameServerId,
        long itemId
    )
    {
        return getCatalogueRecipeUseCase.Execute(itemId, gameServerId);
    }
}
