using System.Text.Json.Nodes;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Core.Settings.Application.Ports;
using Tools.Api.Modules.Core.Settings.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Usecases;

public sealed class UpdateFleetCarrierSettingsUseCase(
    UseCaseAuthorizer authorizer,
    ISettingValueRepository settingValueRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public async Task Execute(FleetCarrierSettingsView settings)
    {
        var alert = JsonValue.Create(settings.BalanceAlertEnabled);
        var threshold = JsonValue.Create((long)settings.BalanceThresholdMonths);
        if (!SettingCatalog.EliteDangerous.CarrierBalanceThresholdMonths.Accepts(threshold))
            throw AppException.Validation("FLEET_CARRIER_THRESHOLD_INVALID", "Le seuil doit être compris entre 1 et 60 mois.");

        await settingValueRepository.SaveForUserAsync(SettingCatalog.EliteDangerous.CarrierBalanceAlert.Code, CurrentUser.UserId, alert);
        await settingValueRepository.SaveForUserAsync(SettingCatalog.EliteDangerous.CarrierBalanceThresholdMonths.Code, CurrentUser.UserId, threshold);
    }
}
