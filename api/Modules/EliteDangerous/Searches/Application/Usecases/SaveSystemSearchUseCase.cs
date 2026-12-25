using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Enregistre une recherche système, visible par tous.
public sealed class SaveSystemSearchUseCase(
    UseCaseAuthorizer authorizer,
    ISavedSearchRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Moderator;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<SavedSearchView> Execute(string name, BodySearchCriteria criteria) =>
        await repository.Add(SavedSearch.ForSystem(name, criteria))
        ?? throw AppException.Conflict("SEARCH_CODE_TAKEN", "Une recherche système porte déjà ce nom.");
}
