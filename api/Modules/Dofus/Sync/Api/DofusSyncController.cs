using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Usecases;

namespace Tools.Api.Modules.Dofus.Sync.Api;

// Appelée par les crons d'extraction du NAS après une mise à jour du jeu, ou à la main (Bruno).
[ApiController]
[Route("dofus/{gameVersionId:int}/sync")]
public class DofusSyncController : ControllerBase
{
    [HttpPost]
    public Task<DofusSyncResult> Sync(
        [FromServices] SyncDofusDataUseCase syncDofusDataUseCase,
        [FromRoute] int gameVersionId
    )
    {
        return syncDofusDataUseCase.Execute(gameVersionId);
    }
}
