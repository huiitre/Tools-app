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

public sealed class DeleteTodoUseCase(
    UseCaseAuthorizer authorizer,
    ITodoRepository todoRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Todolist;

    public async Task Execute(long todolistId, long todoId)
    {
        await using var transaction = await transactionManager.BeginAsync();
        if (!await todoRepository.Delete(todolistId, todoId, CurrentUser.UserId)) throw TodolistErrors.TodoNotFound();
        await transaction.CommitAsync();
    }
}
