using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Workshops.Application.Commands;
using Tools.Api.Modules.Dofus.Workshops.Application.Ports;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

public sealed class UpdateWorkshopTagUseCase(
    UseCaseAuthorizer authorizer,
    IWorkshopTagRepository workshopTagRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task<WorkshopTagView> Execute(UpdateWorkshopTagCommand command)
    {
        var userId = CurrentUser.UserId;
        var tag = await workshopTagRepository.FindOwned(userId, command.TagId) ?? throw WorkshopErrors.TagNotFound();

        if (await workshopTagRepository.ExistsOtherWithName(userId, command.TagId, command.Name))
            throw WorkshopErrors.TagNameTaken();

        tag.Update(command.Name, command.Color);

        await using var transaction = await transactionManager.BeginAsync();
        await workshopTagRepository.Update(userId, tag);
        await transaction.CommitAsync();

        return new WorkshopTagView(command.TagId, tag.Name, tag.Color);
    }
}
