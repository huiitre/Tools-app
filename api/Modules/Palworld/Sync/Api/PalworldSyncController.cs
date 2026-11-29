using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Palworld.Sync.Application.Data;
using Tools.Api.Modules.Palworld.Sync.Application.Usecases;

namespace Tools.Api.Modules.Palworld.Sync.Api;

// Appelée par le script de l'extracteur du NAS (update_palworld.sh) après une extraction.
[ApiController]
[Route("palworld/sync")]
public sealed class PalworldSyncController : ControllerBase
{
    [HttpPost]
    public Task<PalworldGlobalSyncReport> Sync(
        [FromServices] SyncPalworldUseCase syncPalworldUseCase
    )
    {
        return syncPalworldUseCase.Execute();
    }
}
