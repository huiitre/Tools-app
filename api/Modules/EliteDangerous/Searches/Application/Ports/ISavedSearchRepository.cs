using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

public interface ISavedSearchRepository
{
    // Celles d'un type (SearchType) : recherches système d'abord, puis celles de l'utilisateur.
    Task<List<SavedSearchView>> FindAllVisibleBy(long userId, string type);

    // Null si le code d'une recherche système est déjà pris.
    Task<SavedSearchView?> Add(SavedSearch search);

    // Nom et critères ; le code ne change pas. Null si aucune recherche du même propriétaire et du même type n'a cet identifiant.
    Task<SavedSearchView?> Update(long searchId, SavedSearch search);

    // Faux si la recherche n'existe pas ou n'appartient pas à l'utilisateur.
    Task<bool> Delete(long searchId, long userId);

    // Faux si aucune recherche système n'a cet identifiant.
    Task<bool> DeleteSystem(long searchId);
}

// Code : recherche système seulement, nul pour celle d'un utilisateur.
// Criteria : un ISearchCriteria, déclaré object pour que l'API rende tous ses champs.
public sealed record SavedSearchView(
    long Id, string? Code, string Name, string Type, object Criteria, DateTime CreatedAt, DateTime UpdatedAt);
