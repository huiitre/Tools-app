using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tools.Api.IntegrationTests.Fakes;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Contrat HTTP des astres connus avant le scan : ordre des sources, secours d'EDSM, foulé astre par astre.
public sealed class GalaxyTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 3500;

    public GalaxyTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser() =>
        factory.CreateClientForUser(
            Interlocked.Increment(ref nextUserId),
            new Dictionary<string, string> { ["ELITE_DANGEROUS"] = "USER" });

    private FakeKnownBodiesSource Source(string name) => factory.Services.GetRequiredKeyedService<FakeKnownBodiesSource>(name);

    private static async Task<string> SourceOf(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("source").GetString()!;
    }

    [Fact]
    public async Task Spansh_repond_en_premier()
    {
        Source("spansh").Systems[101] = 3;
        Source("edsm").Systems[101] = 5;
        using var client = NewUser();

        Assert.Equal("spansh", await SourceOf(await client.GetAsync("/elite-dangerous/systems/101/bodies")));
    }

    [Fact]
    public async Task Edsm_prend_le_relais_si_spansh_est_en_panne_ou_ignore_le_systeme()
    {
        Source("spansh").Unavailable.Add(102);
        Source("edsm").Systems[102] = 2;
        Source("edsm").Systems[103] = 2;
        using var client = NewUser();

        Assert.Equal("edsm", await SourceOf(await client.GetAsync("/elite-dangerous/systems/102/bodies")));
        Assert.Equal("edsm", await SourceOf(await client.GetAsync("/elite-dangerous/systems/103/bodies")));
    }

    [Fact]
    public async Task Systeme_inconnu_partout_rend_204_et_reste_en_cache()
    {
        using var client = NewUser();
        var before = Source("spansh").Calls;

        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/elite-dangerous/systems/104/bodies")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync("/elite-dangerous/systems/104/bodies")).StatusCode);
        Assert.Equal(before + 1, Source("spansh").Calls);
    }

    [Fact]
    public async Task Sans_le_module_l_acces_est_refuse()
    {
        using var client = factory.CreateClientForUser(Interlocked.Increment(ref nextUserId), new Dictionary<string, string>());

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/elite-dangerous/systems/101/bodies")).StatusCode);
    }

    [Fact]
    public async Task Foule_astre_par_astre_avec_cache_et_limite()
    {
        var footfall = factory.Services.GetRequiredService<FakeFootfallSource>();
        using var client = NewUser();

        var first = await client.GetFromJsonAsync<JsonElement>("/elite-dangerous/systems/105/footfall?bodyIds=2,3");
        Assert.True(first[0].GetProperty("wasFootfalled").GetBoolean());
        Assert.False(first[1].GetProperty("wasFootfalled").GetBoolean());

        var calls = footfall.Calls;
        await client.GetAsync("/elite-dangerous/systems/105/footfall?bodyIds=2,3");
        Assert.Equal(calls, footfall.Calls);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.GetAsync("/elite-dangerous/systems/105/footfall?bodyIds=1,2,3,4,5,6,7")).StatusCode);
    }
}
