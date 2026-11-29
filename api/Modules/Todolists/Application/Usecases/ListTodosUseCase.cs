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

public sealed class ListTodosUseCase(
    UseCaseAuthorizer authorizer,
    ITodolistRepository todolistRepository,
    ITodoRepository todoRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Todolist;

    // Todolist inconnue ou d'un autre : 404, pas une liste vide.
    public async Task<List<TodoView>> Execute(long todolistId)
    {
        if (!await todolistRepository.ExistsForUser(todolistId, CurrentUser.UserId)) throw TodolistErrors.TodolistNotFound();

        var todos = await todoRepository.FindAllByTodolistId(todolistId, CurrentUser.UserId);

        return todos.Select(TodoView.From).ToList();
    }
}
