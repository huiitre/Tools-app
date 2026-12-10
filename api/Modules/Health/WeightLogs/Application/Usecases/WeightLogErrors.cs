using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Usecases;

// Pesée d'un autre ou inexistante : même réponse, l'existence n'est pas divulguée.
internal static class WeightLogErrors
{
    public static AppException WeightLogNotFound() =>
        AppException.NotFound("WEIGHT_LOG_NOT_FOUND", "Pesée introuvable.");
}
