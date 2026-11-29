using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.Modules.Todolists.Application.Ports;

// Chaque méthode porte le userId : la todolist d'un autre est introuvable, jamais modifiable.
public interface ITodolistRepository
{
    Task<List<Todolist>> FindAllByUserId(long userId);
    Task<Todolist?> FindByIdAndUserId(long todolistId, long userId);
    Task<bool> ExistsForUser(long todolistId, long userId);

    Task<long> Create(long userId, Todolist todolist);
    Task<bool> Update(long userId, Todolist todolist);

    // Les todos partent en cascade.
    Task<bool> Delete(long todolistId, long userId);
}
