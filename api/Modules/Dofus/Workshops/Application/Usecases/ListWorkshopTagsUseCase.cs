using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

public sealed class ListWorkshopTagsUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopTagRepository workshopTagRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<WorkshopTagView>> Execute(int gameVersionId) =>
        workshopTagRepository.FindAll(CurrentUser.UserId, gameVersionId);
}
