using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Ateliers de l'utilisateur dans une version du jeu, épinglés d'abord puis par nom.
public sealed class ListWorkshopsUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopReader workshopReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<WorkshopView>> Execute(int gameVersionId) =>
        workshopReader.ListOwned(CurrentUser.UserId, gameVersionId);
}
