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

public sealed class CreateTodoUseCase(
    UseCaseAuthorizer authorizer,
    ITodolistRepository todolistRepository,
    ITodoRepository todoRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Todolist;

    public async Task<long> Execute(CreateTodoCommand command)
    {
        var todo = Todo.Create(
            todolistId: command.TodolistId,
            name: command.Name ?? string.Empty,
            description: command.Description,
            displayOrder: command.DisplayOrder,
            priority: command.Priority is null ? null : TodoPriorities.Parse(command.Priority));

        if (!await todolistRepository.ExistsForUser(command.TodolistId, CurrentUser.UserId)) throw TodolistErrors.TodolistNotFound();

        await using var transaction = await transactionManager.BeginAsync();
        var todoId = await todoRepository.Create(CurrentUser.UserId, todo) ?? throw TodolistErrors.TodolistNotFound();
        await transaction.CommitAsync();

        return todoId;
    }
}
