using Tools.Api.Modules.Dofus.Workshops.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Ports;

// Tags de l'utilisateur : un tag d'un autre est introuvable.
public interface IWorkshopTagRepository
{
    Task<List<WorkshopTagView>> FindAll(long userId, int gameVersionId);

    Task<WorkshopTag?> FindOwned(long userId, long tagId);

    Task<bool> ExistsWithName(long userId, int gameVersionId, string? name);

    Task<bool> ExistsOtherWithName(long userId, long tagId, string? name);

    Task<long> Create(long userId, int gameVersionId, WorkshopTag tag);

    Task Update(long userId, WorkshopTag tag);

    // Le tag est aussi retiré des ateliers qui le portaient.
    Task Delete(long userId, long tagId);
}
