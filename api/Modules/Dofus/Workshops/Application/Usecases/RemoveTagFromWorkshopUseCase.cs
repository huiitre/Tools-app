using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Retirer un tag que l'atelier ne porte pas ne fait rien.
public sealed class RemoveTagFromWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long workshopId, long tagId)
    {
        var userId = CurrentUser.UserId;
        _ = await workshopRepository.FindOwned(userId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();

        await using var transaction = await transactionManager.BeginAsync();
        await workshopRepository.RemoveTag(userId, workshopId, tagId);
        await transaction.CommitAsync();
    }
}
