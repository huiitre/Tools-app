using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Écoute d'EDDN : coupée par la configuration de base, état et réglage réservés aux administrateurs du module.
public sealed class EddnTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private const string StatusUrl = "/elite-dangerous/eddn/status";
    private const string SettingsUrl = "/settings/modules/elite_dangerous";
    private const string Setting = "elite.eddnListening";

    private HttpClient NewUser(long userId, string moduleRole) =>
        factory.CreateClientForUser(userId, new Dictionary<string, string> { ["ELITE_DANGEROUS"] = moduleRole }, "USER");

    [Fact]
    public async Task L_etat_est_reserve_aux_administrateurs_et_l_ecoute_coupee_par_defaut()
    {
        using var admin = NewUser(9501, "ADMIN");
        using var moderator = NewUser(9502, "MODERATOR");

        Assert.Equal(HttpStatusCode.Forbidden, (await moderator.GetAsync(StatusUrl)).StatusCode);

        var status = await admin.GetFromJsonAsync<JsonElement>(StatusUrl);
        Assert.False(status.GetProperty("available").GetBoolean());
        Assert.False(status.GetProperty("listening").GetBoolean());
        Assert.Equal(0, status.GetProperty("received").GetInt64());
    }

    [Fact]
    public async Task Le_debit_est_lisible_par_tout_le_module_et_par_lui_seul()
    {
        using var reader = NewUser(9505, "READ_ONLY");
        using var stranger = factory.CreateClientForUser(9506, new Dictionary<string, string>(), "USER");

        var activity = await reader.GetFromJsonAsync<JsonElement>("/elite-dangerous/eddn/activity");
        Assert.False(activity.GetProperty("available").GetBoolean());
        Assert.Equal(0, activity.GetProperty("messagesPerMinute").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.GetAsync("/elite-dangerous/eddn/activity")).StatusCode);
    }

    [Fact]
    public async Task Seul_un_administrateur_voit_et_change_le_reglage()
    {
        using var admin = NewUser(9503, "ADMIN");
        using var moderator = NewUser(9504, "MODERATOR");
        var body = new { values = new Dictionary<string, object> { [Setting] = false } };

        Assert.DoesNotContain(Setting, await moderator.GetStringAsync(SettingsUrl));
        Assert.Equal(HttpStatusCode.Forbidden, (await moderator.PutAsJsonAsync(SettingsUrl, body)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(SettingsUrl, body)).StatusCode);

        var settings = await admin.GetFromJsonAsync<List<JsonElement>>(SettingsUrl);
        Assert.False(settings!.Single(setting => setting.GetProperty("code").GetString() == Setting).GetProperty("value").GetBoolean());
    }
}
