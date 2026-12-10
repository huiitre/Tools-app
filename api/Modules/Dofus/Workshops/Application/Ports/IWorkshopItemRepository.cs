using Tools.Api.Modules.Dofus.Workshops.Domain;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Ports;

// Objets et ingrédients d'un atelier dont l'appelant a déjà vérifié la propriété.
public interface IWorkshopItemRepository
{
    Task<WorkshopItemContent?> FindItem(long workshopId, long workshopItemId);

    // Objet d'atelier qui porte cet ingrédient, null si l'ingrédient n'est pas dans l'atelier.
    Task<long?> FindWorkshopItemIdOfIngredient(long workshopId, long ingredientId);

    Task<HashSet<long>> FindItemIds(long workshopId);

    // Parmi ces objets, ceux qui existent dans la version du jeu.
    Task<HashSet<long>> FindExistingItemIds(int gameVersionId, IReadOnlyCollection<long> itemIds);

    // Ajoute l'objet avec les ingrédients directs de sa recette, quantités obtenues à 0.
    Task<long> AddItem(long workshopId, long itemId, long quantity);

    // Ajoute sous l'ingrédient les ingrédients de sa recette, quantités obtenues à 0.
    Task AddSubIngredients(long workshopItemId, long parentIngredientId, long craftedItemId);

    Task DeleteItem(long workshopId, long workshopItemId);

    Task UpdateItemQuantity(long workshopItemId, long quantity);

    Task UpdateObtained(IReadOnlyDictionary<long, long> quantityObtainedByIngredientId);

    // Les sous-ingrédients de l'ingrédient partent, avec les leurs.
    Task DeleteSubIngredients(long parentIngredientId);
}
