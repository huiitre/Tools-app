using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Services;

// Critères enregistrés ou reçus en JSON : leur forme dépend du type de la recherche, seul endroit qui le sait.
public static class SearchCriteriaJson
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Write(ISearchCriteria criteria) => JsonSerializer.Serialize(criteria, criteria.GetType(), Json);

    public static ISearchCriteria Read(string type, string criteria) => type switch
    {
        SearchType.Bodies => JsonSerializer.Deserialize<BodySearchCriteria>(criteria, Json)!,
        SearchType.Systems => JsonSerializer.Deserialize<SystemSearchCriteria>(criteria, Json)!,
        _ => throw CriteriaRules.Invalid("Type de recherche inconnu."),
    };

    // Critères envoyés par un client : une forme invalide est refusée.
    public static ISearchCriteria ReadSent(string type, JsonElement criteria)
    {
        if (criteria.ValueKind != JsonValueKind.Object) throw CriteriaRules.Invalid("Les critères sont obligatoires.");
        try
        {
            return Read(type, criteria.GetRawText());
        }
        catch (JsonException)
        {
            throw CriteriaRules.Invalid("Critères illisibles.");
        }
    }
}
