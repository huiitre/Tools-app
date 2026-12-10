using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Views;

namespace Tools.Api.IntegrationTests.Fakes;

// Versions et serveurs tels qu'en base : Retro (1) et Dofus 3 (3), trois serveurs chacun.
public sealed class InMemoryDofusGameRepository : IGameRepository
{
    private static readonly List<GameVersionView> Versions =
    [
        new(1, "Dofus Retro", "retro"),
        new(3, "Dofus 3", "dofus3")
    ];

    private static readonly List<GameServerView> Servers =
    [
        new(1, 3, "Salar", "salar"),
        new(2, 3, "Brial", "brial"),
        new(4, 1, "Fallanster", "fallanster")
    ];

    public Task<List<GameVersionView>> FindAllVersions() => Task.FromResult(Versions.ToList());

    public Task<List<GameServerView>> FindServersByVersionId(int gameVersionId) =>
        Task.FromResult(Servers.Where(server => server.GameVersionId == gameVersionId).ToList());

    public Task<GameVersionView?> FindVersionByServerId(int gameServerId) =>
        Task.FromResult(Servers.Where(server => server.Id == gameServerId)
            .Select(server => Versions.FirstOrDefault(version => version.Id == server.GameVersionId))
            .FirstOrDefault());

    public Task<GameVersionView?> FindVersionById(int gameVersionId) =>
        Task.FromResult(Versions.FirstOrDefault(version => version.Id == gameVersionId));
}
