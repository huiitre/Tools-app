using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Core.Settings;

// Contrat HTTP des paramètres d'un module, sur ceux du fleet carrier.
public sealed class ModuleSettingsTests : IClassFixture<ApiWebApplicationFactory>
{
    private const string Url = "/settings/modules/elite_dangerous";
    private const string Threshold = "elite.carrierBalanceThresholdMonths";
    private const string Alert = "elite.carrierBalanceAlert";

    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 9000;

    public ModuleSettingsTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser(string? moduleRole = "USER") => factory.CreateClientForUser(
        Interlocked.Increment(ref nextUserId),
        moduleRole is null ? [] : new Dictionary<string, string> { ["ELITE_DANGEROUS"] = moduleRole },
        "USER");

    private static Task<HttpResponseMessage> Put(HttpClient client, string code, object value) =>
        client.PutAsJsonAsync(Url, new { values = new Dictionary<string, object> { [code] = value } });

    private static async Task<List<JsonElement>> Read(HttpClient client, string url = Url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<JsonElement>>())!;
    }

    [Fact]
    public async Task Les_parametres_ont_un_defaut_et_se_modifient_pour_soi()
    {
        using var client = NewUser();
        using var other = NewUser();

        var initial = await Read(client);
        Assert.Equal([Threshold, Alert], initial.Select(setting => setting.GetProperty("code").GetString()));
        Assert.Equal(6, initial[0].GetProperty("value").GetInt32());
        Assert.Equal("INTEGER", initial[0].GetProperty("kind").GetString());
        Assert.Equal(60, initial[0].GetProperty("constraints").GetProperty("max").GetInt32());
        Assert.Equal("USER", initial[0].GetProperty("minRole").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await Put(client, Threshold, 12)).StatusCode);

        Assert.Equal(12, (await Read(client))[0].GetProperty("value").GetInt32());
        Assert.Equal(6, (await Read(other))[0].GetProperty("value").GetInt32());
    }

    [Fact]
    public async Task Une_valeur_refusee_n_enregistre_rien()
    {
        using var client = NewUser();

        var response = await client.PutAsJsonAsync(Url, new { values = new Dictionary<string, object> { [Alert] = false, [Threshold] = 0 } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await Read(client))[1].GetProperty("value").GetBoolean());
    }

    [Fact]
    public async Task Seuls_les_parametres_modifiables_par_l_appelant_sont_proposes_et_acceptes()
    {
        using var readOnly = NewUser("READ_ONLY");
        using var stranger = NewUser(null);
        using var user = NewUser();

        Assert.Empty(await Read(readOnly));
        Assert.Empty(await Read(stranger));
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(readOnly, Threshold, 12)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(stranger, Threshold, 12)).StatusCode);
        // Paramètre d'un autre périmètre, passé par ce module.
        Assert.Equal(HttpStatusCode.Forbidden, (await Put(user, "auth.registrationEnabled", false)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.GetAsync("/settings/modules/inconnu")).StatusCode);
    }
}
