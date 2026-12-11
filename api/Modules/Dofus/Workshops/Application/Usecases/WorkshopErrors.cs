using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Workshops.Application.Usecases;

// Atelier ou tag d'un autre, ou inexistant : même réponse, l'existence n'est pas divulguée.
internal static class WorkshopErrors
{
    public static AppException WorkshopNotFound() =>
        AppException.NotFound("WORKSHOP_NOT_FOUND", "L'atelier spécifié est introuvable.");

    public static AppException WorkshopNameTaken() =>
        AppException.Conflict("WORKSHOP_NAME_TAKEN", "Un atelier avec ce nom existe déjà.");

    public static AppException TagNotFound() =>
        AppException.NotFound("WORKSHOP_TAG_NOT_FOUND", "Le tag spécifié est introuvable.");

    public static AppException TagNameTaken() =>
        AppException.Conflict("WORKSHOP_TAG_NAME_TAKEN", "Un tag avec ce nom existe déjà.");

    public static AppException GameVersionNotFound() =>
        AppException.Validation("GAME_VERSION_NOT_FOUND", "Version du jeu introuvable.");

    public static AppException WorkshopItemNotFound() =>
        AppException.NotFound("WORKSHOP_ITEM_NOT_FOUND", "L'objet de l'atelier est introuvable.");

    public static AppException ItemsInvalid() =>
        AppException.Validation("WORKSHOP_ITEMS_INVALID", "Objet introuvable dans cette version du jeu.");

    public static AppException IngredientNotFound() =>
        AppException.NotFound("WORKSHOP_INGREDIENT_NOT_FOUND", "Ingredient not found");

    public static AppException IngredientNotCrafted() =>
        AppException.Validation("WORKSHOP_INGREDIENT_NOT_CRAFTED", "Ingredient has not been crafted");

    public static AppException IngredientAlreadyCrafted() =>
        AppException.Conflict("WORKSHOP_INGREDIENT_ALREADY_CRAFTED", "L'ingrédient est déjà crafté.");

    public static AppException LinkNotFound() =>
        AppException.NotFound("WORKSHOP_LINK_NOT_FOUND", "Le lien spécifié est introuvable.");
}
