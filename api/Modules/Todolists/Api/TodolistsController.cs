using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Todolists.Application.Commands;
using Tools.Api.Modules.Todolists.Application.Usecases;
using Tools.Api.Modules.Todolists.Application.Views;

namespace Tools.Api.Modules.Todolists.Api;

// Todolists de l'appelant et leurs todos.
[ApiController]
[Route("todolists")]
public class TodolistsController : ControllerBase
{
    [HttpGet]
    public Task<List<TodolistView>> List(
        [FromServices] ListMyTodolistsUseCase listMyTodolistsUseCase
    )
    {
        return listMyTodolistsUseCase.Execute();
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] CreateTodolistUseCase createTodolistUseCase,
        TodolistRequest request
    )
    {
        await createTodolistUseCase.Execute(new CreateTodolistCommand(
            request.Name, request.Active, request.Favorite, request.ColorHex, request.DisplayOrder, request.ModuleCode));

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPatch("{todolistId:long}")]
    public async Task<IActionResult> Update(
        [FromServices] UpdateTodolistUseCase updateTodolistUseCase,
        [FromRoute] long todolistId,
        TodolistRequest request
    )
    {
        await updateTodolistUseCase.Execute(new UpdateTodolistCommand(
            todolistId, request.Name, request.Active, request.Favorite, request.ColorHex, request.DisplayOrder, request.ModuleCode));

        return NoContent();
    }

    [HttpDelete("{todolistId:long}")]
    public async Task<IActionResult> Delete(
        [FromServices] DeleteTodolistUseCase deleteTodolistUseCase,
        [FromRoute] long todolistId
    )
    {
        await deleteTodolistUseCase.Execute(todolistId);

        return NoContent();
    }

    [HttpGet("{todolistId:long}/todos")]
    public Task<List<TodoView>> ListTodos(
        [FromServices] ListTodosUseCase listTodosUseCase,
        [FromRoute] long todolistId
    )
    {
        return listTodosUseCase.Execute(todolistId);
    }

    [HttpPost("{todolistId:long}/todos")]
    public async Task<IActionResult> CreateTodo(
        [FromServices] CreateTodoUseCase createTodoUseCase,
        [FromRoute] long todolistId,
        TodoRequest request
    )
    {
        await createTodoUseCase.Execute(new CreateTodoCommand(
            todolistId, request.Name, request.Description, request.DisplayOrder, request.Priority));

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPatch("{todolistId:long}/todos/{todoId:long}")]
    public async Task<IActionResult> UpdateTodo(
        [FromServices] UpdateTodoUseCase updateTodoUseCase,
        [FromRoute] long todolistId,
        [FromRoute] long todoId,
        TodoRequest request
    )
    {
        await updateTodoUseCase.Execute(new UpdateTodoCommand(
            todolistId, todoId, request.Name, request.Description, request.Completed, request.DisplayOrder, request.Priority));

        return NoContent();
    }

    [HttpDelete("{todolistId:long}/todos/{todoId:long}")]
    public async Task<IActionResult> DeleteTodo(
        [FromServices] DeleteTodoUseCase deleteTodoUseCase,
        [FromRoute] long todolistId,
        [FromRoute] long todoId
    )
    {
        await deleteTodoUseCase.Execute(todolistId, todoId);

        return NoContent();
    }

    // Tout est facultatif : les obligations sont vérifiées par le domaine, avec ses codes d'erreur.
    public sealed record TodolistRequest(string? Name, bool? Active, bool? Favorite, string? ColorHex, long? DisplayOrder, string? ModuleCode);

    // `Completed` est ignoré à la création : une tâche naît non terminée.
    public sealed record TodoRequest(string? Name, string? Description, bool? Completed, long? DisplayOrder, string? Priority);
}
