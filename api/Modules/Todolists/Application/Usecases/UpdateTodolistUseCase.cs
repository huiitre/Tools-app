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

public sealed class UpdateTodolistUseCase(
    UseCaseAuthorizer authorizer,
    ITodolistRepository todolistRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Todolist;

    public async Task Execute(UpdateTodolistCommand command)
    {
        var todolist = await todolistRepository.FindByIdAndUserId(command.TodolistId, CurrentUser.UserId)
            ?? throw TodolistErrors.TodolistNotFound();

        // Les invariants sont revérifiés sur l'état obtenu.
        todolist.Update(command.Name, command.Active, command.Favorite, command.ColorHex, command.DisplayOrder);
        if (command.ModuleCode is not null) todolist.LinkTo(LinkableModule.Resolve(command.ModuleCode, CurrentUser));

        await using var transaction = await transactionManager.BeginAsync();
        if (!await todolistRepository.Update(CurrentUser.UserId, todolist)) throw TodolistErrors.TodolistNotFound();
        await transaction.CommitAsync();
    }
}
