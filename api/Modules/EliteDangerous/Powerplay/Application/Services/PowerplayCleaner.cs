using Tools.Api.Modules.Core.Settings.Application.Services;
using Tools.Api.Modules.Core.Settings.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;

// Supprime les relevés quotidiens au-delà de la durée réglée par les administrateurs ; le dernier état reste toujours.
public sealed class PowerplayCleaner(SettingReader settings, ISystemPowerplayRepository repository)
{
    public async Task<int> Clean(DateTime utcNow)
    {
        var days = await settings.GetGlobal(SettingCatalog.EliteDangerous.PowerplayRetentionDays);
        // Aujourd'hui compte pour un jour : 14 jours gardés, dont celui en cours.
        return await repository.DeleteDailyBefore(DateOnly.FromDateTime(utcNow).AddDays(1 - (int)days));
    }
}
