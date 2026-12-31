using System.Runtime.CompilerServices;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Galaxie dont la lecture ne finit que lorsqu'on l'arrête : l'import reste en cours le temps du test.
public sealed class EndlessGalaxySource : IPopulatedGalaxySource
{
    public Task<IPopulatedGalaxy> Open(CancellationToken cancellationToken) => Task.FromResult<IPopulatedGalaxy>(new Galaxy());

    private sealed class Galaxy : IPopulatedGalaxy
    {
        public double Progress => 0.5;

        public async IAsyncEnumerable<PopulatedSystem> ReadSystems([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            yield return new PopulatedSystem(null, [], []);
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

public sealed class InMemorySpanshImportRepository : ISpanshImportRepository
{
    private SpanshImport? latest;

    public Task<SpanshImport> Add(DateTime startedAt, long startedBy, int maxAgeDays)
    {
        latest = new SpanshImport(1, startedAt, "Test", maxAgeDays, SpanshImportStatus.Running, null, 0, 0, 0, 0);
        return Task.FromResult(latest);
    }

    public Task SaveResult(SpanshImport import)
    {
        latest = import;
        return Task.CompletedTask;
    }

    public Task<SpanshImport?> FindLatest() => Task.FromResult(latest);
}
