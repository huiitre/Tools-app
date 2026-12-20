using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

namespace Tools.Api.IntegrationTests.Fakes;

// Base de la galaxie sans réseau : connaît les systèmes qu'on lui donne, ou tombe en panne sur demande.
public sealed class FakeKnownBodiesSource(string name) : IKnownBodiesSource
{
    public HashSet<long> Unavailable { get; } = [];
    public Dictionary<long, int> Systems { get; } = [];
    public int Calls { get; private set; }

    public string Name => name;

    public Task<KnownSystemView?> FindSystem(long id64, CancellationToken cancellationToken)
    {
        Calls++;
        if (Unavailable.Contains(id64)) throw new GalaxySourceUnavailableException(name, "panne simulée");
        if (!Systems.TryGetValue(id64, out var bodies)) return Task.FromResult<KnownSystemView?>(null);

        var list = Enumerable.Range(1, bodies).Select(id => new KnownBodyView(
            id, $"Test {id}", "planet", "Rocky body", 100 * id, true, false, [], null, null, [], 1.0, 200, 0,
            null, [], null, 0.01, null, 0, 0, [], null)).ToList();
        return Task.FromResult<KnownSystemView?>(new KnownSystemView(id64, "Test", name, list));
    }
}

// Foulé selon la parité de l'astre ; panne sur demande.
public sealed class FakeFootfallSource : IFootfallSource
{
    public bool Unavailable { get; set; }
    public int Calls { get; private set; }

    public Task<BodyFootfallView> FindFootfall(long systemId64, int bodyId, CancellationToken cancellationToken)
    {
        Calls++;
        if (Unavailable) throw new GalaxySourceUnavailableException("fake", "panne simulée");
        return Task.FromResult(new BodyFootfallView(bodyId, bodyId % 2 == 0, null));
    }
}
