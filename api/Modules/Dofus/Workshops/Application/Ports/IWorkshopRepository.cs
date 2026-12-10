using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Ports;

// Ateliers de l'utilisateur : un atelier d'un autre est introuvable.
public interface IWorkshopRepository
{
    Task<Workshop?> FindOwned(long userId, long workshopId);

    Task<bool> ExistsWithName(long userId, int gameVersionId, string? name);

    // Un autre atelier de la même version porte-t-il déjà ce nom ?
    Task<bool> ExistsOtherWithName(long userId, long workshopId, string? name);

    Task<long> Create(long userId, int gameVersionId, Workshop workshop);

    Task Update(long userId, Workshop workshop);

    // Objets, ingrédients, liens, tags, classes et métiers de l'atelier partent avec lui.
    Task Delete(long userId, long workshopId);

    // Seuls les tags de l'utilisateur sont posés ; un tag déjà posé est ignoré.
    Task AddTags(long userId, long workshopId, IReadOnlyCollection<long> tagIds);

    Task RemoveTag(long userId, long workshopId, long tagId);
}
