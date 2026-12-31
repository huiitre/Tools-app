using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;

// Dernier état de chaque système et relevé du jour. Un relevé plus ancien que celui en base ne l'écrase jamais.
public interface ISystemPowerplayRepository
{
    // Vrai si le relevé a été enregistré.
    Task<bool> Save(SystemPowerplay powerplay);

    // Sans effet sur un système encore inconnu.
    Task<bool> SaveIfKnown(SystemPowerplay powerplay);

    // Rend le nombre de relevés quotidiens supprimés.
    Task<int> DeleteDailyBefore(DateOnly day);
}
