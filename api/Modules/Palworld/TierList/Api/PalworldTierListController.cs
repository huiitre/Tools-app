using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Palworld.TierList.Application.Data;
using Tools.Api.Modules.Palworld.TierList.Application.Usecases;
using Tools.Api.Modules.Palworld.TierList.Application.Views;

namespace Tools.Api.Modules.Palworld.TierList.Api;

[ApiController]
[Route("palworld/tierlist")]
public sealed class PalworldTierListController : ControllerBase
{
    // { source: { catégorie: [ { tier, palIds } ] } }
    [HttpGet]
    public Task<Dictionary<string, Dictionary<string, List<TierGroupView>>>> Get(
        [FromServices] GetTierListUseCase getTierListUseCase
    )
    {
        return getTierListUseCase.Execute();
    }

    [HttpPost("admin/sync")]
    public Task<TierListSyncReport> Sync(
        [FromServices] SyncTierListUseCase syncTierListUseCase
    )
    {
        return syncTierListUseCase.Execute();
    }
}
