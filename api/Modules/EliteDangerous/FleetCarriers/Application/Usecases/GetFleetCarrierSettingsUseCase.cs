using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class GetFleetCarrierSettingsUseCase(
    UseCaseAuthorizer authorizer,
    FleetCarrierSettingsReader settingsReader
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<FleetCarrierSettingsView> Execute() => settingsReader.For(CurrentUser.UserId);
}
