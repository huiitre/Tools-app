using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

public interface ISavedSearchRepository
{
    // Recherches système d'abord, puis celles de l'utilisateur.
    Task<List<SavedSearchView>> FindAllVisibleBy(long userId);

    // Null si le code d'une recherche système est déjà pris.
    Task<SavedSearchView?> Add(SavedSearch search);

    // Nom et critères ; le code ne change pas. Null si aucune recherche du même propriétaire n'a cet identifiant.
    Task<SavedSearchView?> Update(long searchId, SavedSearch search);

    // Faux si la recherche n'existe pas ou n'appartient pas à l'utilisateur.
    Task<bool> Delete(long searchId, long userId);

    // Faux si aucune recherche système n'a cet identifiant.
    Task<bool> DeleteSystem(long searchId);
}

// Code : recherche système seulement, nul pour celle d'un utilisateur.
public sealed record SavedSearchView(
    long Id, string? Code, string Name, string Type, BodySearchCriteria Criteria, DateTime CreatedAt, DateTime UpdatedAt);
