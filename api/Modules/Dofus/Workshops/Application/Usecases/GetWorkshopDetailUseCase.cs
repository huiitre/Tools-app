using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Tout utilisateur du module peut ouvrir l'atelier d'un autre, en lecture seule.
public sealed class GetWorkshopDetailUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    IWorkshopReader workshopReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopDetailView> Execute(long workshopId, int gameVersionId)
    {
        _ = await gameRepository.FindVersionById(gameVersionId) ?? throw WorkshopErrors.GameVersionNotFound();

        return await workshopReader.GetDetail(CurrentUser.UserId, workshopId, gameVersionId)
            ?? throw WorkshopErrors.WorkshopNotFound();
    }
}
