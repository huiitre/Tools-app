using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Ajoute une amélioration voulue, vérifiée contre les plans connus.
public sealed class AddWishlistLineUseCase(
    UseCaseAuthorizer authorizer,
    IEngineeringWishlistRepository repository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<WishlistLine> Execute(NewWishlistLine line)
    {
        if (line.Problem(new BlueprintIndex(await catalogue.FindShipBlueprints())) is { } problem)
        {
            throw AppException.Validation("ENGINEERING_WISHLIST_INVALID", problem);
        }
        return await repository.Add(CurrentUser.UserId, line)
            ?? throw AppException.NotFound("ENGINEERING_COMMANDER_UNKNOWN", "Commandant inconnu : laisse Tools lire le journal du jeu.");
    }
}
