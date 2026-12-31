using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Ordre de passage chez les ingénieurs et déblocages utiles à la wishlist, ou à un seul vaisseau ou projet, pour chaque commandant de l'utilisateur.
public sealed class ListEngineerPlansUseCase(
    UseCaseAuthorizer authorizer,
    ShoppingListReader shoppingListReader,
    ICommanderStateRepository repository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<EngineerPlan>> Execute(GalacticPosition from, int? shipId, long? buildId)
    {
        var states = (await repository.FindAllByUserId(CurrentUser.UserId)).ToDictionary(state => state.CommanderFid);
        var engineers = await catalogue.FindEngineers();
        return [.. (await shoppingListReader.Read(CurrentUser.UserId, shipId, buildId))
            .Where(shopping => states.ContainsKey(shopping.CommanderFid))
            .Select(shopping => EngineerPlan.Of(states[shopping.CommanderFid], shopping, engineers, from))];
    }
}
