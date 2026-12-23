using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class RecordFleetCarrierUseCase(
    UseCaseAuthorizer authorizer,
    IFleetCarrierRepository fleetCarrierRepository,
    ISystemPositionSource systemPositionSource,
    FleetCarrierSettingsReader settingsReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<FleetCarrierView> Execute(string commanderFid, string commanderName, CarrierObservation observation, CancellationToken cancellationToken)
    {
        if (observation.CarrierId <= 0) throw AppException.Validation("FLEET_CARRIER_INVALID", "Identifiant de fleet carrier invalide.");

        var known = await fleetCarrierRepository.FindOrCreate(CurrentUser.UserId, commanderFid, commanderName, observation.CarrierId);
        var located = observation with { Position = await Locate(observation.Position, known, cancellationToken) };

        // La ligne vient d'être lue ou créée : elle existe.
        var updated = (await fleetCarrierRepository.Update(known.Id, CurrentUser.UserId, carrier => carrier.Observe(located)))!;
        var settings = await settingsReader.For(CurrentUser.UserId);

        return FleetCarrierView.From(updated, settings.BalanceThresholdMonths, DateTime.UtcNow);
    }

    // Le journal ne donne pas les coordonnées du carrier : la route les connaît souvent, sinon une base de la galaxie.
    private async Task<CarrierPosition?> Locate(CarrierPosition? seen, FleetCarrier known, CancellationToken cancellationToken)
    {
        if (seen is null || seen.HasCoordinates) return seen;
        if (known.Position is { HasCoordinates: true } current && current.SystemAddress == seen.SystemAddress)
            return seen with { X = current.X, Y = current.Y, Z = current.Z };
        if (known.Route?.Steps.Find(step => step.SystemAddress == seen.SystemAddress) is { } step)
            return seen with { X = step.X, Y = step.Y, Z = step.Z };

        var found = await systemPositionSource.Find(seen.SystemAddress, cancellationToken);
        return found is null ? seen : seen with { X = found.X, Y = found.Y, Z = found.Z };
    }
}
