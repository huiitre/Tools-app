using Tools.Api.Modules.Dofus.Breeds.Domain;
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

    // Atelier de n'importe quel utilisateur, s'il est dans cette version.
    Task<bool> ExistsInVersion(long workshopId, int gameVersionId);

    // Objets de l'atelier et leur multiplicateur, dans l'ordre d'ajout.
    Task<List<WorkshopItemQuantity>> FindItemQuantities(long workshopId);

    Task<int> CountLinks(long workshopId);

    Task<WorkshopLink?> FindLink(long workshopId, long linkId);

    Task<long> AddLink(long workshopId, WorkshopLinkSource source, string url, string label);

    Task UpdateLink(long workshopId, long linkId, string url, string label);

    // Nombre de liens supprimés : 0 si le lien n'est pas dans l'atelier.
    Task<int> DeleteLink(long workshopId, long linkId);

    // asset_id des classes de cette version parmi celles demandées.
    Task<Dictionary<long, long>> FindBreedAssetIds(int gameVersionId, IReadOnlyCollection<long> breedIds);

    // Seulement si l'atelier est dans cette version ; une classe déjà posée est ignorée.
    Task AddBreeds(long workshopId, int gameVersionId, IReadOnlyDictionary<long, BreedSex> sexByBreedId);

    Task RemoveBreed(long workshopId, long breedId);

    // Seulement les métiers de la version de l'atelier, si c'est celle-ci ; un métier déjà posé est ignoré.
    Task AddJobs(long workshopId, int gameVersionId, IReadOnlyCollection<long> jobIds);

    Task RemoveJob(long workshopId, long jobId);
}

public sealed record WorkshopItemQuantity(long ItemId, long Quantity);
