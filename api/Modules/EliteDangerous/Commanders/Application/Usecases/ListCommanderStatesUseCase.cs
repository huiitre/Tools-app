using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Commanders.Application.Usecases;

// État d'ingénierie de chaque commandant de l'utilisateur.
public sealed class ListCommanderStatesUseCase(
    UseCaseAuthorizer authorizer,
    ICommanderStateRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<CommanderState>> Execute() => repository.FindAllByUserId(CurrentUser.UserId);
}
