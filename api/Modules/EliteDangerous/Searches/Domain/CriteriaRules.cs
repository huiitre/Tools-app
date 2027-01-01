using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Règles communes aux critères de toutes les recherches.
public static class CriteriaRules
{
    public const double MaxRadius = 10_000;
    private const int MaxChoices = 100;
    private const int MaxNameLength = 100;

    public static void ValidateArea(string? origin, string? destination, double radius)
    {
        if (radius is not (> 0 and <= MaxRadius)) throw Invalid($"Le rayon doit être compris entre 0 et {MaxRadius:0} al.");
        if (origin?.Length > MaxNameLength || destination?.Length > MaxNameLength) throw Invalid("Nom de système trop long.");
    }

    public static void ValidateChoices(List<string>? choices)
    {
        if (choices is null) throw Invalid("Une liste de choix manque.");
        if (choices.Count > MaxChoices) throw Invalid("Trop de choix dans une liste.");
        if (choices.Any(choice => choice is null || choice.Length > MaxNameLength)) throw Invalid("Choix invalide dans une liste.");
    }

    public static void ValidateRange(ValueRange? range, string label)
    {
        if (range is null) throw Invalid($"Critère « {label} » manquant.");
        if (range.Min < 0 || range.Max < 0) throw Invalid($"Critère « {label} » : une valeur ne peut pas être négative.");
        if (range.Min > range.Max) throw Invalid($"Critère « {label} » : le minimum dépasse le maximum.");
    }

    public static AppException Invalid(string message) => AppException.Validation("SEARCH_CRITERIA_INVALID", message);
}
