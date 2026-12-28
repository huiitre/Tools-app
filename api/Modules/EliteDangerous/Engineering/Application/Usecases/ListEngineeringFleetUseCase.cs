using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Vaisseaux de chaque commandant de l'utilisateur, modules nommés et améliorations actuelles reconnues.
public sealed class ListEngineeringFleetUseCase(
    UseCaseAuthorizer authorizer,
    ICommanderStateRepository repository,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<EngineeringFleet>> Execute()
    {
        var states = await repository.FindAllByUserId(CurrentUser.UserId);
        var symbols = states.SelectMany(state => state.Ships).SelectMany(ship => ship.Modules ?? []).Select(module => module.Item).Distinct().ToList();
        var modules = (await catalogue.FindModules(symbols)).ToDictionary(module => module.Symbol);
        var blueprints = new BlueprintIndex(await catalogue.FindShipBlueprints());
        return [.. states.Select(state => EngineeringFleet.Of(state, modules, blueprints))];
    }
}
