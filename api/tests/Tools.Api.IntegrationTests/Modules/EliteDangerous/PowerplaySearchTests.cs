using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Recherche Powerplay : réservée aux utilisateurs du module, depuis une position ou un système connu.
public sealed class PowerplaySearchTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private const string Url = "/elite-dangerous/powerplay/systems?power=Yuri%20Grom";

    private HttpClient NewUser(long userId, Dictionary<string, string> modules) => factory.CreateClientForUser(userId, modules, "USER");

    [Fact]
    public async Task Sans_le_module_la_recherche_est_refusee()
    {
        using var outsider = NewUser(9701, []);

        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"{Url}&objective=UNDERMINING&origin=Sol")).StatusCode);
    }

    [Fact]
    public async Task Le_depart_est_une_position_ou_un_systeme_connu()
    {
        using var user = NewUser(9702, new Dictionary<string, string> { ["ELITE_DANGEROUS"] = "READ_ONLY" });

        var fromPosition = await user.GetFromJsonAsync<JsonElement>($"{Url}&objective=REINFORCEMENT&states=Fortified&service=PowerContact&avoidAnarchy=true&x=1.5&y=2&z=-3");
        Assert.Equal(1.5, fromPosition.GetProperty("origin").GetProperty("x").GetDouble());
        var system = fromPosition.GetProperty("systems")[0];
        Assert.Equal(("Fortified", "Yuri Grom"), (system.GetProperty("state").GetString(), system.GetProperty("controllingPower").GetString()));
        Assert.True(system.GetProperty("anarchy").GetBoolean());
        // Les noms des Puissances servent de clés : ils gardent leur casse.
        Assert.Equal(0.1, system.GetProperty("conflictProgress").GetProperty("Yuri Grom").GetDouble());

        var check = (await user.GetFromJsonAsync<JsonElement>($"{Url}&objective=REINFORCEMENT&service=SearchRescue&origin=Sol")).GetProperty("originCheck");
        Assert.Equal(("Fighting", "Sol", "Thyrrs Hammer"),
            (check.GetProperty("verdict").GetString(), check.GetProperty("systemName").GetString(), check.GetProperty("stationName").GetString()));

        // Système imposé : l'objectif et l'état ne comptent pas.
        var imposed = await user.GetFromJsonAsync<JsonElement>($"{Url}&objective=ACQUISITION&system=Sol&x=1&y=2&z=3");
        Assert.Equal(JsonValueKind.Null, imposed.GetProperty("originCheck").ValueKind);
        Assert.Equal(2, imposed.GetProperty("systems")[0].GetProperty("systemAddress").GetInt64());
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}&objective=ACQUISITION&system=Inconnu&origin=Sol")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync($"{Url}&objective=ACQUISITION&origin=Sol")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}&objective=ACQUISITION&origin=Nulle%20part")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}&objective=ACQUISITION")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}&objective=ACQUISITION&states=Inconnu&origin=Sol")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}&objective=ACQUISITION&service=Bar&origin=Sol")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}&objective=AUTRE&origin=Sol")).StatusCode);
    }
}
