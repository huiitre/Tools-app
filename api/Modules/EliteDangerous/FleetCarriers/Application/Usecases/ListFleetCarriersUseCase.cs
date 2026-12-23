using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class ListFleetCarriersUseCase(
    UseCaseAuthorizer authorizer,
    IFleetCarrierRepository fleetCarrierRepository,
    FleetCarrierSettingsReader settingsReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task<List<FleetCarrierView>> Execute()
    {
        var carriers = await fleetCarrierRepository.FindAllByUserId(CurrentUser.UserId);
        var settings = await settingsReader.For(CurrentUser.UserId);

        return carriers.Select(carrier => FleetCarrierView.From(carrier, settings.BalanceThresholdMonths, DateTime.UtcNow)).ToList();
    }
}
