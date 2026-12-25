using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Modifie une recherche système, pour tout le monde.
public sealed class UpdateSystemSearchUseCase(
    UseCaseAuthorizer authorizer,
    ISavedSearchRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Moderator;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<SavedSearchView> Execute(long searchId, string name, BodySearchCriteria criteria) =>
        await repository.Update(searchId, SavedSearch.ForSystem(name, criteria))
        ?? throw AppException.NotFound("SEARCH_NOT_FOUND", "Recherche introuvable.");
}
