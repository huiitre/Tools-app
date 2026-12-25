using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Modifie une recherche de l'utilisateur.
public sealed class UpdateSearchUseCase(
    UseCaseAuthorizer authorizer,
    ISavedSearchRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<SavedSearchView> Execute(long searchId, string name, BodySearchCriteria criteria) =>
        await repository.Update(searchId, SavedSearch.ForUser(CurrentUser.UserId, name, criteria))
        ?? throw AppException.NotFound("SEARCH_NOT_FOUND", "Recherche introuvable.");
}
