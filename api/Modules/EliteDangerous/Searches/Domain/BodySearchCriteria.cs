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
    DateOnly? UpdatedBefore) : ISearchCriteria
{
    string ISearchCriteria.Type => SearchType.Bodies;

    public void Validate()
    {
        CriteriaRules.ValidateArea(Origin, Destination, Radius);
        foreach (var choices in new[] { Subtypes, Atmospheres, VolcanismTypes }) CriteriaRules.ValidateChoices(choices);
        if (MinBiologicalSignals < 0 || MinMappingValue < 0) throw CriteriaRules.Invalid("Un minimum ne peut pas être négatif.");
        CriteriaRules.ValidateRange(Temperature, "température");
        CriteriaRules.ValidateRange(Gravity, "gravité");
        CriteriaRules.ValidateRange(DistanceToArrival, "distance à l'étoile");
        CriteriaRules.ValidateRange(Pressure, "pression");
    }

    public ISearchCriteria WithoutEndpoints() => this with { Origin = null, Destination = null };
}

public sealed record ValueRange(double? Min, double? Max)
{
    public bool IsEmpty() => Min is null && Max is null;
}
