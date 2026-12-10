using Tools.Api.Modules.Dofus.Game.Application.Views;

namespace Tools.Api.Modules.Dofus.Game.Application.Ports;

public interface IGameRepository
{
    Task<List<GameVersionView>> FindAllVersions();
    Task<List<GameServerView>> FindServersByVersionId(int gameVersionId);
}
