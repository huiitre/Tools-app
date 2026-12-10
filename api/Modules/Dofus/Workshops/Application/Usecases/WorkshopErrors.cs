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
}
