using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// État d'ingénierie de chaque commandant de l'utilisateur.
public sealed class ListEngineeringStatesUseCase(
    UseCaseAuthorizer authorizer,
    ICommanderEngineeringRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<CommanderEngineering>> Execute() => repository.FindAllByUserId(CurrentUser.UserId);
}
