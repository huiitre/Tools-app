using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Game.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Commands;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

public sealed class CreateWorkshopUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    IWorkshopRepository workshopRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    // Deux ateliers d'un même utilisateur ne portent pas le même nom dans une version.
    public async Task<WorkshopView> Execute(CreateWorkshopCommand command)
    {
        _ = await gameRepository.FindVersionById(command.GameVersionId) ?? throw WorkshopErrors.GameVersionNotFound();

        var userId = CurrentUser.UserId;
        if (await workshopRepository.ExistsWithName(userId, command.GameVersionId, command.Name))
            throw WorkshopErrors.WorkshopNameTaken();

        var workshop = Workshop.Create(command.Name);

        await using var transaction = await transactionManager.BeginAsync();
        var workshopId = await workshopRepository.Create(userId, command.GameVersionId, workshop);
        await transaction.CommitAsync();

        return new WorkshopView(workshopId, workshop.Name, workshop.Active, [], [], workshop.Pinned, [], [], []);
    }
}
