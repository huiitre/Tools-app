using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Todolists.Application.Commands;
using Tools.Api.Modules.Todolists.Application.Ports;
using Tools.Api.Modules.Todolists.Application.Views;
using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.Modules.Todolists.Application.Usecases;

public sealed class CreateTodolistUseCase(
    UseCaseAuthorizer authorizer,
    ITodolistRepository todolistRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Todolist;

    public async Task<long> Execute(CreateTodolistCommand command)
    {
        var todolist = Todolist.Create(
            name: command.Name ?? string.Empty,
            active: command.Active,
            favorite: command.Favorite,
            colorHex: command.ColorHex,
            displayOrder: command.DisplayOrder);
        if (command.ModuleCode is not null) todolist.LinkTo(LinkableModule.Resolve(command.ModuleCode, CurrentUser));

        await using var transaction = await transactionManager.BeginAsync();
        var todolistId = await todolistRepository.Create(CurrentUser.UserId, todolist);
        await transaction.CommitAsync();

        return todolistId;
    }
}
