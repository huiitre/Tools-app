using Tools.Api.Modules.Todolists.Application.Ports;
using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Todolists et todos en mémoire. Reproduit ce que le SQL garantit : filtre sur le propriétaire,
// todo rattaché à sa todolist, suppression en cascade.
public sealed class InMemoryTodolistRepository : ITodolistRepository, ITodoRepository
{
    private readonly object gate = new();
    private readonly List<(long UserId, Todolist Todolist)> todolists = [];
    private readonly List<Todo> todos = [];
    private long nextTodolistId = 1;
    private long nextTodoId = 1;

    private bool Owns(long todolistId, long userId) =>
        todolists.Any(entry => entry.UserId == userId && entry.Todolist.Id == todolistId);

    public Task<List<Todolist>> FindAllByUserId(long userId)
    {
        lock (gate)
        {
            return Task.FromResult(todolists
                .Where(entry => entry.UserId == userId)
                .Select(entry => entry.Todolist)
                .OrderBy(todolist => todolist.DisplayOrder).ThenBy(todolist => todolist.Id)
                .Select(Copy)
                .ToList());
        }
    }

    public Task<Todolist?> FindByIdAndUserId(long todolistId, long userId)
    {
        lock (gate)
        {
            var found = todolists.FirstOrDefault(entry => entry.UserId == userId && entry.Todolist.Id == todolistId);
            return Task.FromResult(found.Todolist is null ? null : Copy(found.Todolist));
        }
    }

    public Task<bool> ExistsForUser(long todolistId, long userId)
    {
        lock (gate) return Task.FromResult(Owns(todolistId, userId));
    }

    public Task<long> Create(long userId, Todolist todolist)
    {
        lock (gate)
        {
            var id = nextTodolistId++;
            todolists.Add((userId, Todolist.Rehydrate(
                id, todolist.Name, todolist.Active, todolist.Favorite, todolist.ColorHex, todolist.DisplayOrder, todolist.Module)));
            return Task.FromResult(id);
        }
    }

    public Task<bool> Update(long userId, Todolist todolist)
    {
        lock (gate)
        {
            var index = todolists.FindIndex(entry => entry.UserId == userId && entry.Todolist.Id == todolist.Id);
            if (index < 0) return Task.FromResult(false);
            todolists[index] = (userId, Copy(todolist));
            return Task.FromResult(true);
        }
    }

    public Task<bool> Delete(long todolistId, long userId)
    {
        lock (gate)
        {
            if (!Owns(todolistId, userId)) return Task.FromResult(false);
            todolists.RemoveAll(entry => entry.Todolist.Id == todolistId);
            todos.RemoveAll(todo => todo.TodolistId == todolistId);
            return Task.FromResult(true);
        }
    }

    public Task<List<Todo>> FindAllByTodolistId(long todolistId, long userId)
    {
        lock (gate)
        {
            return Task.FromResult(!Owns(todolistId, userId)
                ? []
                : todos.Where(todo => todo.TodolistId == todolistId)
                    .OrderBy(todo => todo.DisplayOrder).ThenBy(todo => todo.Id)
                    .Select(Copy)
                    .ToList());
        }
    }

    public Task<Todo?> FindById(long todolistId, long todoId, long userId)
    {
        lock (gate)
        {
            var todo = Owns(todolistId, userId)
                ? todos.FirstOrDefault(candidate => candidate.Id == todoId && candidate.TodolistId == todolistId)
                : null;
            return Task.FromResult(todo is null ? null : Copy(todo));
        }
    }

    public Task<long?> Create(long userId, Todo todo)
    {
        lock (gate)
        {
            if (!Owns(todo.TodolistId, userId)) return Task.FromResult<long?>(null);
            var id = nextTodoId++;
            todos.Add(Todo.Rehydrate(
                id, todo.TodolistId, todo.Name, todo.Description, todo.Completed, todo.DisplayOrder, todo.Priority));
            return Task.FromResult<long?>(id);
        }
    }

    public Task<bool> Update(long userId, Todo todo)
    {
        lock (gate)
        {
            if (!Owns(todo.TodolistId, userId)) return Task.FromResult(false);
            var index = todos.FindIndex(candidate => candidate.Id == todo.Id && candidate.TodolistId == todo.TodolistId);
            if (index < 0) return Task.FromResult(false);
            todos[index] = Copy(todo);
            return Task.FromResult(true);
        }
    }

    public Task<bool> Delete(long todolistId, long todoId, long userId)
    {
        lock (gate)
        {
            if (!Owns(todolistId, userId)) return Task.FromResult(false);
            return Task.FromResult(todos.RemoveAll(todo => todo.Id == todoId && todo.TodolistId == todolistId) > 0);
        }
    }

    // Copies : un use case qui modifie l'entité lue ne doit pas écrire en mémoire sans passer par Update.
    private static Todolist Copy(Todolist todolist) => Todolist.Rehydrate(
        todolist.Id!.Value, todolist.Name, todolist.Active, todolist.Favorite, todolist.ColorHex, todolist.DisplayOrder, todolist.Module);

    private static Todo Copy(Todo todo) => Todo.Rehydrate(
        todo.Id!.Value, todo.TodolistId, todo.Name, todo.Description, todo.Completed, todo.DisplayOrder, todo.Priority);
}
