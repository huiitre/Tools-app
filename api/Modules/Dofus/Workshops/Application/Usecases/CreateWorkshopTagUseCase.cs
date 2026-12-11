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

public sealed class CreateWorkshopTagUseCase(
    UseCaseAuthorizer authorizer,
    IGameRepository gameRepository,
    IWorkshopTagRepository workshopTagRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    // Deux tags d'un même utilisateur ne portent pas le même nom dans une version.
    public async Task<WorkshopTagView> Execute(CreateWorkshopTagCommand command)
    {
        _ = await gameRepository.FindVersionById(command.GameVersionId) ?? throw WorkshopErrors.GameVersionNotFound();

        var userId = CurrentUser.UserId;
        if (await workshopTagRepository.ExistsWithName(userId, command.GameVersionId, command.Name))
            throw WorkshopErrors.TagNameTaken();

        var tag = WorkshopTag.Create(command.Name, command.Color);

        await using var transaction = await transactionManager.BeginAsync();
        var tagId = await workshopTagRepository.Create(userId, command.GameVersionId, tag);
        await transaction.CommitAsync();

        return new WorkshopTagView(tagId, tag.Name, tag.Color);
    }
}
