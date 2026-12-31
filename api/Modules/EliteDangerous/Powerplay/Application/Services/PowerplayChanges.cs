using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;

// Systèmes relevés depuis le dernier envoi aux pages ouvertes : seul le relevé le plus récent de chacun est gardé.
public sealed class PowerplayChanges
{
    private readonly Lock gate = new();
    private Dictionary<long, SystemPowerplay> pending = [];

    public void Add(SystemPowerplay system)
    {
        lock (gate)
        {
            if (!pending.TryGetValue(system.SystemAddress, out var known) || known.ObservedAt < system.ObservedAt)
            {
                pending[system.SystemAddress] = system;
            }
        }
    }

    // Rend les changements en attente et repart de zéro.
    public IReadOnlyCollection<SystemPowerplay> TakeAll()
    {
        lock (gate)
        {
            var changes = pending;
            pending = [];
            return changes.Values;
        }
    }
}
