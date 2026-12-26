using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Todolists.Application.Usecases;

// Ressource d'un autre ou inexistante : même réponse, l'existence n'est pas divulguée.
internal static class TodolistErrors
{
    public static AppException TodolistNotFound() =>
        AppException.NotFound("TODOLIST_NOT_FOUND", "Todolist introuvable.");

    public static AppException ModuleInvalid() =>
        AppException.Validation("TODOLIST_MODULE_INVALID", "Ce module n'existe pas, ne vous est pas ouvert ou ne peut pas être lié.");

    // Couvre aussi un todo rangé dans une autre todolist que celle de la route.
    public static AppException TodoNotFound() =>
        AppException.NotFound("TODO_NOT_FOUND", "Tâche introuvable.");
}
