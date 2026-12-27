using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Health.Meals.Application.Usecases;

// Repas d'un autre ou inexistant : même réponse, l'existence n'est pas divulguée.
internal static class MealErrors
{
    public static AppException MealNotFound() =>
        AppException.NotFound("MEAL_NOT_FOUND", "Repas introuvable.");
}
