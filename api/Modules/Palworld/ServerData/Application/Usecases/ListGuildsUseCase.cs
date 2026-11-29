using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Usecases;

// Les guildes encore présentes sur le serveur, avec leurs joueurs et leurs bases.
public sealed class ListGuildsUseCase(
    UseCaseAuthorizer authorizer,
    IGuildQueryRepository guildQueryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<GuildSummaryView>> Execute()
    {
        return guildQueryRepository.FindAllWithMembersAndBases();
    }
}
