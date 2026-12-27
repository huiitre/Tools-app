using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Liste de courses de chaque commandant de l'utilisateur, pour toute sa wishlist ou pour un seul vaisseau ou projet.
public sealed class ListShoppingListsUseCase(
    UseCaseAuthorizer authorizer,
    ShoppingListReader shoppingListReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<ShoppingList>> Execute(int? shipId, long? buildId)
    {
        return shoppingListReader.Read(CurrentUser.UserId, shipId, buildId);
    }
}
