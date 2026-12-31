using Tools.Api.Modules.EliteDangerous.Conflicts.Domain;

namespace Tools.Api.Modules.EliteDangerous.Conflicts.Application.Ports;

// Dernier relevé des conflits de chaque système. Un relevé plus ancien que celui en base ne l'écrase jamais.
public interface ISystemConflictRepository
{
    Task Save(SystemConflicts conflicts);

    // Sans effet sur un système encore inconnu.
    Task SaveIfKnown(SystemConflicts conflicts);
}
