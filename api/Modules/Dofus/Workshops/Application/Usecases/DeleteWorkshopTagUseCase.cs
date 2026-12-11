using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

public sealed class DeleteWorkshopTagUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopTagRepository workshopTagRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long tagId)
    {
        var userId = CurrentUser.UserId;
        _ = await workshopTagRepository.FindOwned(userId, tagId) ?? throw WorkshopErrors.TagNotFound();

        await using var transaction = await transactionManager.BeginAsync();
        await workshopTagRepository.Delete(userId, tagId);
        await transaction.CommitAsync();
    }
}
