using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Essais automatiques d'une ligne pour un plan pas encore enregistré.
public sealed class PreviewAutomaticRollsUseCase(
    UseCaseAuthorizer authorizer,
    IEngineeringWishlistRepository repository,
    IEngineeringCatalogue catalogue,
    WishlistRollsReader wishlistRollsReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<int>> Execute(long lineId, string blueprint, List<int> rolls, string? experimental, bool wholeWishlist)
    {
        var known = (await repository.FindAllByUserId(CurrentUser.UserId)).FirstOrDefault(line => line.Id == lineId)
            ?? throw AppException.NotFound("ENGINEERING_WISHLIST_LINE_NOT_FOUND", "Ligne de wishlist introuvable.");
        var changed = known with { Blueprint = blueprint, Rolls = rolls, ManualRolls = false, Experimental = experimental };
        if (changed.ToNew().Problem(new BlueprintIndex(await catalogue.FindShipBlueprints())) is { } problem)
        {
            throw AppException.Validation("ENGINEERING_WISHLIST_INVALID", problem);
        }
        return await wishlistRollsReader.RollsOf(CurrentUser.UserId, changed, wholeWishlist);
    }
}
