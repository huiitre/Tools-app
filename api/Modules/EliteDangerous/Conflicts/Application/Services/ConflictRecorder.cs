using Tools.Api.Modules.EliteDangerous.Common.Domain;
using Tools.Api.Modules.EliteDangerous.Conflicts.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Conflicts.Domain;

namespace Tools.Api.Modules.EliteDangerous.Conflicts.Application.Services;

// Enregistre les conflits d'un système visité. Sans conflit, seul un système déjà connu est mis à jour : les siens sont finis.
public sealed class ConflictRecorder(ISystemConflictRepository repository)
{
    public Task Record(SystemConflicts conflicts, DateTime utcNow)
    {
        if (PlayerClock.IsAhead(conflicts.ObservedAt, utcNow)) return Task.CompletedTask;
        return conflicts.Conflicts.Count > 0 ? repository.Save(conflicts) : repository.SaveIfKnown(conflicts);
    }
}
