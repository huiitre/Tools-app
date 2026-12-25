using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Supprime une recherche de l'utilisateur.
public sealed class DeleteSearchUseCase(
    UseCaseAuthorizer authorizer,
    ISavedSearchRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(long searchId)
    {
        if (!await repository.Delete(searchId, CurrentUser.UserId)) throw AppException.NotFound("SEARCH_NOT_FOUND", "Recherche introuvable.");
    }
}
