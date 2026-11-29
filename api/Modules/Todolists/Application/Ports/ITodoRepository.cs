using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.Modules.Todolists.Application.Ports;

// Un todo est désigné par sa todolist et son id, toujours filtré sur le propriétaire de la todolist.
public interface ITodoRepository
{
    Task<List<Todo>> FindAllByTodolistId(long todolistId, long userId);
    Task<Todo?> FindById(long todolistId, long todoId, long userId);

    // null si la todolist n'existe pas ou n'appartient pas à l'appelant.
    Task<long?> Create(long userId, Todo todo);
    Task<bool> Update(long userId, Todo todo);
    Task<bool> Delete(long todolistId, long todoId, long userId);
}
