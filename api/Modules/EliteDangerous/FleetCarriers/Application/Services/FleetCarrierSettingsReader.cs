using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Core.Settings.Application.Services;
using Tools.Api.Modules.Core.Settings.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;

// Réglages du fleet carrier d'un utilisateur, lisibles aussi depuis une tâche de fond.
public sealed class FleetCarrierSettingsReader(SettingReader settings)
{
    public async Task<FleetCarrierSettingsView> For(long userId)
    {
        // Réglages posés par personne : le rôle exact n'intervient pas dans leur lecture.
        var audience = new SettingAudience(userId, null, new Dictionary<ModuleCode, RoleCode> { [ModuleCode.EliteDangerous] = RoleCode.User });

        return new FleetCarrierSettingsView(
            await settings.GetFor(SettingCatalog.EliteDangerous.CarrierBalanceAlert, audience),
            (int)await settings.GetFor(SettingCatalog.EliteDangerous.CarrierBalanceThresholdMonths, audience));
    }
}
