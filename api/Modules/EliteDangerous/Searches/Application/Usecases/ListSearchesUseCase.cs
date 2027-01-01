using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Recherches de l'utilisateur et recherches système.
public sealed class ListSearchesUseCase(
    UseCaseAuthorizer authorizer,
    ISavedSearchRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<SavedSearchView>> Execute(string type) => repository.FindAllVisibleBy(CurrentUser.UserId, type);
}
