namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Critères d'une recherche enregistrable, quel que soit ce qui est cherché.
public interface ISearchCriteria
{
    // Une valeur de SearchType.
    string Type { get; }

    void Validate();

    // Une recherche partagée ne dit pas où se trouve celui qui l'a enregistrée.
    ISearchCriteria WithoutEndpoints();
}

// Ce qu'une recherche cherche.
public static class SearchType
{
    public const string Bodies = "BODIES";
    public const string Systems = "SYSTEMS";
}
