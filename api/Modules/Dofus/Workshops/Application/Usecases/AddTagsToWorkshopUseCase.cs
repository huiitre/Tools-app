using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

public sealed class AddTagsToWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long workshopId, IReadOnlyCollection<long> tagIds)
    {
        var userId = CurrentUser.UserId;
        _ = await workshopRepository.FindOwned(userId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();
        if (tagIds.Count == 0) return;

        await using var transaction = await transactionManager.BeginAsync();
        await workshopRepository.AddTags(userId, workshopId, tagIds);
        await transaction.CommitAsync();
    }
}
