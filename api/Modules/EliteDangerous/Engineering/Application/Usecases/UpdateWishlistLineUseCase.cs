using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Change le plan, les essais ou l'expérimental d'une ligne ; le module visé reste le même.
public sealed class UpdateWishlistLineUseCase(
    UseCaseAuthorizer authorizer,
    IEngineeringWishlistRepository repository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<WishlistLine> Execute(long lineId, string? blueprint, List<int> rolls, bool manualRolls, string? experimental)
    {
        var known = (await repository.FindAllByUserId(CurrentUser.UserId)).FirstOrDefault(line => line.Id == lineId) ?? throw NotFound();
        var changed = known with { Blueprint = blueprint, Rolls = rolls, ManualRolls = manualRolls, Experimental = experimental };
        if (changed.ToNew().Problem(new BlueprintIndex(await catalogue.FindShipBlueprints())) is { } problem)
        {
            throw AppException.Validation("ENGINEERING_WISHLIST_INVALID", problem);
        }
        return await repository.Update(CurrentUser.UserId, changed) ? changed : throw NotFound();
    }

    private static AppException NotFound() =>
        AppException.NotFound("ENGINEERING_WISHLIST_LINE_NOT_FOUND", "Ligne de wishlist introuvable.");
}
