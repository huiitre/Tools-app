using Tools.Api.Modules.EliteDangerous.Common.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;

// Enregistre le Powerplay d'un système visité. Sans Powerplay, seul un système déjà connu est mis à jour : il l'a perdu.
public sealed class PowerplayRecorder(ISystemPowerplayRepository repository)
{
    // Vrai si le relevé a été enregistré : ni daté du futur, ni plus ancien que celui en base.
    public Task<bool> Record(SystemPowerplay powerplay, DateTime utcNow)
    {
        if (PlayerClock.IsAhead(powerplay.ObservedAt, utcNow)) return Task.FromResult(false);
        return powerplay.HasPowerplay ? repository.Save(powerplay) : repository.SaveIfKnown(powerplay);
    }
}
