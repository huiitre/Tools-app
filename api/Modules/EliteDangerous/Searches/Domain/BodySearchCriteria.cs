using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Critères d'une recherche de corps célestes ; une liste vide ou une borne absente ne filtre rien.
// Origin, Destination : noms de systèmes. Avec une arrivée, Radius est la distance à la ligne droite entre les deux.
// Gravity en g, Temperature en K, Pressure en atm, DistanceToArrival en secondes-lumière.
public sealed record BodySearchCriteria(
    string? Origin,
    string? Destination,
    double Radius,
    List<string> Subtypes,
    List<string> Atmospheres,
    List<string> VolcanismTypes,
    ValueRange Temperature,
    ValueRange Gravity,
    ValueRange DistanceToArrival,
    ValueRange Pressure,
    int? MinBiologicalSignals,
    int? MinMappingValue,
    DateOnly? UpdatedBefore)
{
    public const double MaxRadius = 10_000;
    private const int MaxChoices = 100;
    private const int MaxNameLength = 100;

    public void Validate()
    {
        if (Radius is not (> 0 and <= MaxRadius)) throw Invalid($"Le rayon doit être compris entre 0 et {MaxRadius:0} al.");
        if (Subtypes.Count > MaxChoices || Atmospheres.Count > MaxChoices || VolcanismTypes.Count > MaxChoices) throw Invalid("Trop de choix dans une liste.");
        if (Origin?.Length > MaxNameLength || Destination?.Length > MaxNameLength) throw Invalid("Nom de système trop long.");
        if (Subtypes.Concat(Atmospheres).Concat(VolcanismTypes).Any(choice => choice is null || choice.Length > MaxNameLength)) throw Invalid("Choix invalide dans une liste.");
        if (MinBiologicalSignals < 0 || MinMappingValue < 0) throw Invalid("Un minimum ne peut pas être négatif.");
        Validate(Temperature, "température");
        Validate(Gravity, "gravité");
        Validate(DistanceToArrival, "distance à l'étoile");
        Validate(Pressure, "pression");
    }

    // Une recherche partagée ne dit pas où se trouve celui qui l'a enregistrée.
    public BodySearchCriteria WithoutEndpoints() => this with { Origin = null, Destination = null };

    private static void Validate(ValueRange range, string label)
    {
        if (range.Min < 0 || range.Max < 0) throw Invalid($"Critère « {label} » : une valeur ne peut pas être négative.");
        if (range.Min > range.Max) throw Invalid($"Critère « {label} » : le minimum dépasse le maximum.");
    }

    private static AppException Invalid(string message) => AppException.Validation("SEARCH_CRITERIA_INVALID", message);
}

public sealed record ValueRange(double? Min, double? Max)
{
    public bool IsEmpty() => Min is null && Max is null;
}
