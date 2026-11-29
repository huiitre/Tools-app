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

public sealed class UpdateTodoUseCase(
    UseCaseAuthorizer authorizer,
    ITodoRepository todoRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Todolist;

    public async Task Execute(UpdateTodoCommand command)
    {
        var todo = await todoRepository.FindById(command.TodolistId, command.TodoId, CurrentUser.UserId)
            ?? throw TodolistErrors.TodoNotFound();

        todo.Update(
            command.Name,
            command.Description,
            command.Completed,
            command.DisplayOrder,
            command.Priority is null ? null : TodoPriorities.Parse(command.Priority));

        await using var transaction = await transactionManager.BeginAsync();
        if (!await todoRepository.Update(CurrentUser.UserId, todo)) throw TodolistErrors.TodoNotFound();
        await transaction.CommitAsync();
    }
}
