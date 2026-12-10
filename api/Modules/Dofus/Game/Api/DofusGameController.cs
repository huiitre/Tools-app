using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Dofus.Game.Application.Usecases;
using Tools.Api.Modules.Dofus.Game.Application.Views;

namespace Tools.Api.Modules.Dofus.Game.Api;

// Versions du jeu et serveurs, base du sélecteur de jeu du front.
[ApiController]
[Route("dofus")]
public class DofusGameController : ControllerBase
{
    [HttpGet("game-versions")]
    public Task<List<GameVersionView>> ListVersions(
        [FromServices] ListGameVersionsUseCase listGameVersionsUseCase
    )
    {
        return listGameVersionsUseCase.Execute();
    }

    [HttpGet("game-servers")]
    public Task<List<GameServerView>> ListServers(
        [FromServices] ListGameServersUseCase listGameServersUseCase,
        [FromHeader(Name = DofusHeaders.GameVersionId), BindRequired] int gameVersionId
    )
    {
        return listGameServersUseCase.Execute(gameVersionId);
    }
}
