using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Services;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Courtier le plus proche : quand la source est interrogée, et quand la réponse gardée suffit.
public sealed class NearestTraderFinderTests
{
    private static readonly GalacticPosition Here = new(1, 2, 3);

    [Fact]
    public async Task La_source_n_est_redemandee_que_pour_une_autre_position_ou_une_autre_famille()
    {
        var source = new FakeSource();
        var finder = new NearestTraderFinder(source, new MemoryCache(new MemoryCacheOptions()), NullLogger<NearestTraderFinder>.Instance);

        await finder.Find("RAW_MATERIAL", Here, CancellationToken.None);
        await finder.Find("RAW_MATERIAL", new GalacticPosition(1, 2, 3), CancellationToken.None);
        Assert.Equal(1, source.Calls);

        await finder.Find("ENCODED_MATERIAL", Here, CancellationToken.None);
        await finder.Find("RAW_MATERIAL", new GalacticPosition(9, 2, 3), CancellationToken.None);
        Assert.Equal(3, source.Calls);
    }

    [Fact]
    public async Task Une_panne_ne_donne_rien_et_n_est_pas_gardee()
    {
        var source = new FakeSource { Down = true };
        var finder = new NearestTraderFinder(source, new MemoryCache(new MemoryCacheOptions()), NullLogger<NearestTraderFinder>.Instance);
        Assert.Empty(await finder.Find("RAW_MATERIAL", Here, CancellationToken.None));

        source.Down = false;
        Assert.Single(await finder.Find("RAW_MATERIAL", Here, CancellationToken.None));
    }

    private sealed class FakeSource : IMaterialTraderSource
    {
        public int Calls { get; private set; }
        public bool Down { get; set; }

        public Task<List<NearestTrader>> FindNearest(string family, GalacticPosition from, CancellationToken cancellationToken)
        {
            Calls++;
            if (Down) throw new GalaxySourceUnavailableException("spansh", "panne");
            return Task.FromResult<List<NearestTrader>>([new NearestTrader(family, "Station", "Système", 10, 20)]);
        }
    }
}
