using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Palworld.Catalog.Application.Usecases;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Api;

// Catalogue statique du jeu, chaque liste en un appel, sans pagination.
[ApiController]
[Route("palworld")]
public sealed class PalworldCatalogController : ControllerBase
{
    [HttpGet("pals")]
    public Task<List<PalListItemView>> ListPals(
        [FromServices] ListPalsUseCase listPalsUseCase
    )
    {
        return listPalsUseCase.Execute();
    }

    [HttpGet("items")]
    public Task<List<ItemCatalogView>> ListItems(
        [FromServices] ListItemsUseCase listItemsUseCase
    )
    {
        return listItemsUseCase.Execute();
    }

    [HttpGet("passive-skills")]
    public Task<List<PassiveSkillCatalogItemView>> ListPassiveSkills(
        [FromServices] ListPassiveSkillsUseCase listPassiveSkillsUseCase
    )
    {
        return listPassiveSkillsUseCase.Execute();
    }

    [HttpGet("shop/merchants")]
    public Task<List<MerchantView>> ListMerchants(
        [FromServices] ListMerchantsUseCase listMerchantsUseCase
    )
    {
        return listMerchantsUseCase.Execute();
    }
}
