using Tools.Api.Modules.Dofus.Items.Application.Views;
using Tools.Api.Modules.Dofus.Workshops.Application.Views;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Ports;

// Ateliers complets (tags, liens, classes, métiers, objets et ingrédients), prêts à afficher.
public interface IWorkshopReader
{
    // Sans zones de farm : la liste n'en affiche pas.
    Task<List<WorkshopView>> ListOwned(long userId, int gameVersionId);

    Task<WorkshopView> GetOwned(long userId, long workshopId);

    // Atelier de n'importe quel utilisateur, avec les zones de farm ; null s'il n'est pas dans cette version.
    Task<WorkshopDetailView?> GetDetail(long viewerUserId, long workshopId, int gameVersionId);

    // Objets choisis d'un atelier, avec les zones de farm.
    Task<List<WorkshopItemView>> GetItems(long workshopId, IReadOnlyCollection<long> workshopItemIds);

    // 100 objets craftables au plus, par nom, absents de l'atelier ; query vide = tous.
    Task<List<ItemView>> SearchCraftableItems(int gameVersionId, string gameVersionCode, long workshopId, string? query);
}
