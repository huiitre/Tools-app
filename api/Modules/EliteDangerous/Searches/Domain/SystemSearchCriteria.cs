namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Critères d'une recherche de systèmes ; une liste vide ou une borne absente ne filtre rien.
// Allegiances, FactionStates, Governments : ceux de la faction qui contrôle le système. Economies : l'économie principale.
// MaxAgeDays : ancienneté du relevé, en jours ; une recherche enregistrée reste ainsi valable plus tard.
public sealed record SystemSearchCriteria(
    string? Origin,
    string? Destination,
    double Radius,
    List<string> Allegiances,
    List<string> FactionStates,
    List<string> Governments,
    List<string> Economies,
    List<string> Securities,
    ValueRange Population,
    int? MaxAgeDays) : ISearchCriteria
{
    private const int MaxAge = 3650;

    string ISearchCriteria.Type => SearchType.Systems;

    public void Validate()
    {
        CriteriaRules.ValidateArea(Origin, Destination, Radius);
        foreach (var choices in new[] { Allegiances, FactionStates, Governments, Economies, Securities }) CriteriaRules.ValidateChoices(choices);
        CriteriaRules.ValidateRange(Population, "population");
        if (MaxAgeDays is < 1 or > MaxAge) throw CriteriaRules.Invalid($"L'ancienneté du relevé doit être comprise entre 1 et {MaxAge} jours.");
    }

    public ISearchCriteria WithoutEndpoints() => this with { Origin = null, Destination = null };
}
