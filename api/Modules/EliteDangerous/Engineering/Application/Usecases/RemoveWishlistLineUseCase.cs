using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

public sealed class RemoveWishlistLineUseCase(
    UseCaseAuthorizer authorizer,
    IEngineeringWishlistRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(long lineId)
    {
        if (!await repository.Delete(CurrentUser.UserId, lineId))
        {
            throw AppException.NotFound("ENGINEERING_WISHLIST_LINE_NOT_FOUND", "Ligne de wishlist introuvable.");
        }
    }
}
