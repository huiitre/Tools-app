using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Palworld.ServerData.Application.Data;
using Tools.Api.Modules.Palworld.ServerData.Application.Usecases;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Api;

// Données importées depuis les snapshots du serveur (guildes, bases, Pals possédés).
//
// Les identifiants de route ne portent pas de contrainte `:guid` : un identifiant mal formé
// doit rendre 400, pas 404.
[ApiController]
[Route("palworld/server-data")]
public sealed class PalworldServerDataController : ControllerBase
{
    [HttpPost("admin/sync")]
    public Task<ServerDataSyncReport> Sync(
        [FromServices] ImportServerSnapshotsUseCase importServerSnapshotsUseCase
    )
    {
        return importServerSnapshotsUseCase.Execute();
    }

    [HttpGet("guilds")]
    public Task<List<GuildSummaryView>> ListGuilds(
        [FromServices] ListGuildsUseCase listGuildsUseCase
    )
    {
        return listGuildsUseCase.Execute();
    }

    [HttpGet("inventory")]
    public Task<ServerDataInventoryView> GetInventory(
        [FromServices] GetServerInventoryUseCase getServerInventoryUseCase
    )
    {
        return getServerInventoryUseCase.Execute();
    }

    [HttpGet("bases/{baseId}/pals")]
    public Task<List<PalInstanceSummaryView>> ListBasePals(
        [FromServices] ListBasePalsUseCase listBasePalsUseCase,
        [FromRoute] Guid baseId
    )
    {
        return listBasePalsUseCase.Execute(baseId);
    }

    [HttpGet("pal-instances/{instanceId}/history")]
    public Task<List<PalInstanceSnapshotView>> ListPalInstanceHistory(
        [FromServices] ListPalInstanceHistoryUseCase listPalInstanceHistoryUseCase,
        [FromRoute] Guid instanceId
    )
    {
        return listPalInstanceHistoryUseCase.Execute(instanceId);
    }
}
