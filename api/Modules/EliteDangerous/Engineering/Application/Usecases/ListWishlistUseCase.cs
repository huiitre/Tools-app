using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Wishlist d'ingénierie de chaque commandant de l'utilisateur, avec les essais à prévoir.
public sealed class ListWishlistUseCase(
    UseCaseAuthorizer authorizer,
    WishlistRollsReader wishlistRollsReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<WishlistLine>> Execute() => wishlistRollsReader.ReadByProject(CurrentUser.UserId);
}
