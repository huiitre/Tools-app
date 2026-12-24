using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Fixe la quantité voulue d'une recette hors modules de vaisseau ; 0 la retire.
public sealed class SaveCraftWishUseCase(
    UseCaseAuthorizer authorizer,
    ICraftWishRepository repository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(CraftWish wish)
    {
        if (wish.Problem(await catalogue.FindCraftRecipes()) is { } problem)
        {
            throw AppException.Validation("ENGINEERING_CRAFT_WISH_INVALID", problem);
        }
        if (!await repository.Save(CurrentUser.UserId, wish))
        {
            throw AppException.NotFound("ENGINEERING_COMMANDER_UNKNOWN", "Commandant inconnu : laisse Tools lire le journal du jeu.");
        }
    }
}
