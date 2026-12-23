using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Enregistre ce que Tools a lu dans le journal : stocks, rangs chez les ingénieurs, équipement des vaisseaux.
public sealed class RecordEngineeringStateUseCase(
    UseCaseAuthorizer authorizer,
    ICommanderEngineeringRepository repository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<CommanderEngineering> Execute(string commanderFid, string commanderName, EngineeringObservation observation)
    {
        Validate(observation);
        return repository.Update(CurrentUser.UserId, commanderFid, commanderName, state => (state with { CommanderName = commanderName }).Observe(observation));
    }

    private static void Validate(EngineeringObservation observation)
    {
        var lines = new[]
        {
            observation.Materials?.Items, observation.Cargo?.Items, observation.ShipLocker?.Items,
            observation.ShipLocker?.Components, observation.ShipLocker?.Consumables, observation.ShipLocker?.Data
        }.SelectMany(list => list ?? []);
        if (lines.Any(line => string.IsNullOrWhiteSpace(line.Symbol) || line.Count < 0))
        {
            throw AppException.Validation("ENGINEERING_STOCK_INVALID", "Une ligne de stock n'a pas de symbole ou a une quantité négative.");
        }
        if (observation.Ships.Any(ship => ship.ShipId < 0 || string.IsNullOrWhiteSpace(ship.Type)))
        {
            throw AppException.Validation("ENGINEERING_SHIP_INVALID", "Un vaisseau n'a pas d'identifiant ou de type.");
        }
    }
}
