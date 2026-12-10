using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Game.Application.Views;

namespace Tools.Api.Modules.Dofus.Game.Application.Usecases;

public sealed class ListGameVersionsUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<GameVersionView>> Execute()
    {
        return gameRepository.FindAllVersions();
    }
}
