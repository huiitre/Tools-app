using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class AbandonCarrierRouteUseCase(
    UseCaseAuthorizer authorizer,
    IFleetCarrierRepository fleetCarrierRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(long fleetCarrierId)
    {
        _ = await fleetCarrierRepository.Update(fleetCarrierId, CurrentUser.UserId, carrier => carrier.AbandonRoute())
            ?? throw AppException.NotFound("FLEET_CARRIER_NOT_FOUND", "Fleet carrier introuvable.");
    }
}
