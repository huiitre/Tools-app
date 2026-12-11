using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Les métiers d'une autre version du jeu sont ignorés.
public sealed class AddJobsToWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopReader workshopReader,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopView> Execute(long workshopId, int gameVersionId, IReadOnlyCollection<long> jobIds)
    {
        var userId = CurrentUser.UserId;
        _ = await workshopRepository.FindOwned(userId, workshopId) ?? throw WorkshopErrors.WorkshopNotFound();

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await workshopRepository.AddJobs(workshopId, gameVersionId, jobIds);
            await transaction.CommitAsync();
        }

        return await workshopReader.GetOwned(userId, workshopId);
    }
}
