using Tools.Api.Modules.Dofus.Game.Application.Views;

namespace Tools.Api.Modules.Dofus.Game.Application.Ports;

public interface IGameRepository
{
    Task<List<GameVersionView>> FindAllVersions();
    Task<List<GameServerView>> FindServersByVersionId(int gameVersionId);

    // Version du serveur, null si le serveur n'existe pas.
    Task<GameVersionView?> FindVersionByServerId(int gameServerId);

    Task<GameVersionView?> FindVersionById(int gameVersionId);
}
