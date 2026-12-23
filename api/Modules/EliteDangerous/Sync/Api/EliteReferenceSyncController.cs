using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.EliteDangerous.Sync.Application;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Usecases;

namespace Tools.Api.Modules.EliteDangerous.Sync.Api;

// Synchro manuelle ; l'extracteur la lance lui-même après chaque mise à jour. Droits : contrôle dans le use case.
[ApiController]
[Route("internal/elite-dangerous/sync")]
public sealed class EliteReferenceSyncController : ControllerBase
{
    [HttpPost]
    public Task<EliteReferenceSyncReport> Sync([FromServices] SyncEliteReferenceDataUseCase syncEliteReferenceDataUseCase)
    {
        return syncEliteReferenceDataUseCase.Execute();
    }
}
