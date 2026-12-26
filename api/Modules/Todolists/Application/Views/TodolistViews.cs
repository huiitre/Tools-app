using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.Modules.Todolists.Application.Views;

public sealed record TodolistView(
    long Id,
    string Name,
    bool Active,
    bool Favorite,
    string ColorHex,
    long DisplayOrder,
    string? ModuleCode)
{
    public static TodolistView From(Todolist todolist) => new(
        todolist.Id!.Value,
        todolist.Name,
        todolist.Active,
        todolist.Favorite,
        todolist.ColorHex,
        todolist.DisplayOrder,
        todolist.Module?.ToCode());
}

public sealed record TodoView(
    long Id,
    long TodolistId,
    string Name,
    string? Description,
    bool Completed,
    long DisplayOrder,
    string Priority)
{
    public static TodoView From(Todo todo) => new(
        todo.Id!.Value,
        todo.TodolistId,
        todo.Name,
        todo.Description,
        todo.Completed,
        todo.DisplayOrder,
        todo.Priority.ToString());
}
