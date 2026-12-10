using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Commands;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Renommer, archiver (Active) ou épingler ; rend l'atelier complet.
public sealed class UpdateWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopRepository workshopRepository,
    IWorkshopReader workshopReader,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopView> Execute(UpdateWorkshopCommand command)
    {
        var userId = CurrentUser.UserId;
        var workshop = await workshopRepository.FindOwned(userId, command.WorkshopId)
            ?? throw WorkshopErrors.WorkshopNotFound();

        if (await workshopRepository.ExistsOtherWithName(userId, command.WorkshopId, command.Name))
            throw WorkshopErrors.WorkshopNameTaken();

        workshop.Update(command.Name, command.Active, command.Pinned);

        await using (var transaction = await transactionManager.BeginAsync())
        {
            await workshopRepository.Update(userId, workshop);
            await transaction.CommitAsync();
        }

        return await workshopReader.GetOwned(userId, command.WorkshopId);
    }
}
