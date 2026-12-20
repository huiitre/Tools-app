using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Contrat HTTP de l'historique d'exobiologie : droits, validation, rejeu sans doublon.
public sealed class ExobiologyTests : IClassFixture<ApiWebApplicationFactory>
{
    private const string EliteModuleCode = "ELITE_DANGEROUS";

    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 3000;

    public ExobiologyTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser(string role = "USER") =>
        factory.CreateClientForUser(
            Interlocked.Increment(ref nextUserId),
            new Dictionary<string, string> { [EliteModuleCode] = role });

    private static object Sample(string scanType = "Log") => new
    {
        sampledAt = "2026-06-10T18:55:55Z",
        scanType,
        genusSymbol = "$Codex_Ent_Stratum_Genus_Name;",
        speciesSymbol = "$Codex_Ent_Stratum_07_Name;",
        speciesName = "Stratum Tectonicas",
        variantSymbol = "$Codex_Ent_Stratum_07_M_Name;",
        variantName = "Stratum Tectonicas - Vert",
        systemAddress = 7252723115753,
        systemName = (string?)null,
        bodyId = 10,
        bodyName = (string?)null,
        expectedValue = 19010800,
        bonusExpected = true,
    };

    private static object Batch(params object[] items) => new { commander = new { fid = "F386967", name = "huiitre" }, items };

    private static async Task<int> Inserted(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("inserted").GetInt32();
    }

    [Fact]
    public async Task Un_envoi_rejoue_n_ajoute_rien()
    {
        using var client = NewUser();

        Assert.Equal(1, await Inserted(await client.PostAsJsonAsync("/elite-dangerous/exobiology/samples", Batch(Sample()))));
        Assert.Equal(0, await Inserted(await client.PostAsJsonAsync("/elite-dangerous/exobiology/samples", Batch(Sample()))));
    }

    [Fact]
    public async Task Ventes_et_morts_sont_enregistrees()
    {
        using var client = NewUser();
        var line = new
        {
            soldAt = "2026-06-11T18:09:09Z", marketId = 4268656643,
            stationName = (string?)null, lineIndex = 0, genusSymbol = "g", speciesSymbol = "s", speciesName = "S",
            variantSymbol = "v", variantName = "V", value = 19010800, bonus = 0,
        };
        var secondLine = line with { lineIndex = 1 };
        var death = new { diedAt = "2026-06-12T10:00:00Z", lostCount = 1, lostExpectedValue = 19010800 };

        Assert.Equal(2, await Inserted(await client.PostAsJsonAsync("/elite-dangerous/exobiology/sales", Batch(line, secondLine))));
        Assert.Equal(1, await Inserted(await client.PostAsJsonAsync("/elite-dangerous/exobiology/deaths", Batch(death))));
    }

    [Fact]
    public async Task Un_type_de_prelevement_inconnu_est_refuse()
    {
        using var client = NewUser();

        using var response = await client.PostAsJsonAsync("/elite-dangerous/exobiology/samples", Batch(Sample("Scan")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Un_compte_en_lecture_seule_ne_peut_pas_ecrire()
    {
        using var client = NewUser("READ_ONLY");

        using var response = await client.PostAsJsonAsync("/elite-dangerous/exobiology/samples", Batch(Sample()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task L_historique_refuse_une_periode_inversee()
    {
        using var client = NewUser("READ_ONLY");

        using var ok = await client.GetAsync("/elite-dangerous/exobiology/history?from=2026-06-01T00:00:00Z&to=2026-07-01T00:00:00Z");
        using var inverted = await client.GetAsync("/elite-dangerous/exobiology/history?from=2026-07-01T00:00:00Z&to=2026-06-01T00:00:00Z");

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, inverted.StatusCode);
    }
}
