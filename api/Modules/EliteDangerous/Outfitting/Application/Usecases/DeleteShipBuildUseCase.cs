using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Application.Usecases;

// Supprime un projet ; ses lignes de wishlist partent avec lui.
public sealed class DeleteShipBuildUseCase(
    UseCaseAuthorizer authorizer,
    IShipBuildRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(long buildId)
    {
        if (!await repository.Delete(CurrentUser.UserId, buildId))
        {
            throw AppException.NotFound("SHIP_BUILD_NOT_FOUND", "Projet introuvable.");
        }
    }
}
