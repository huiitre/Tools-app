using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Searches.Application.Usecases;

// Supprime une recherche système, pour tout le monde.
public sealed class DeleteSystemSearchUseCase(
    UseCaseAuthorizer authorizer,
    ISavedSearchRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Moderator;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(long searchId)
    {
        if (!await repository.DeleteSystem(searchId)) throw AppException.NotFound("SEARCH_NOT_FOUND", "Recherche introuvable.");
    }
}
