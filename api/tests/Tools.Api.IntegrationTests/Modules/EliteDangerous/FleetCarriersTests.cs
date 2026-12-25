using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Contrat HTTP du fleet carrier : droits, relevés, itinéraire, réglages, alerte de solde.
public sealed class FleetCarriersTests : IClassFixture<ApiWebApplicationFactory>
{
    private const string EliteModuleCode = "ELITE_DANGEROUS";
    private const string Url = "/elite-dangerous/fleet-carriers";

    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 4000;

    public FleetCarriersTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser(string role = "USER") =>
        factory.CreateClientForUser(Interlocked.Increment(ref nextUserId), new Dictionary<string, string> { [EliteModuleCode] = role });

    private static object State(long balance = 1_000_179_145, long system = 2553081219419, string at = "2026-12-22T19:30:10Z") => new
    {
        commanderFid = "F1",
        commanderName = "Test",
        carrierId = 3713152768,
        callsign = "ABC-123",
        name = "TEST",
        finance = new { balance, availableBalance = balance, at = "2026-12-22T19:00:00Z" },
        fuel = new { tonnes = 1000, at = "2026-12-22T19:00:00Z" },
        status = new
        {
            services = new[] { new { role = "Refuel", installed = true, enabled = true }, new { role = "Shipyard", installed = false, enabled = false } },
            totalCapacity = 25000, freeSpace = 20408, cargo = 1422, reservedSpace = 2000, dockingAccess = "all", pendingDecommission = false,
            at = "2026-12-22T19:00:00Z", holdTritium = 1415,
        },
        position = new { systemAddress = system, systemName = "Système", at },
    };

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static MultipartFormDataContent RouteFile(string content = Route)
    {
        return new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(content)), "file", "route.json" } };
    }

    private const string Route = """
        { "result": { "tritium_stored": 0, "jumps": [
          { "id64": "2553081219419", "name": "Eototari", "x": -97.9, "y": -80.2, "z": -147.3, "distance": 0, "must_restock": 1, "restock_amount": 1010 },
          { "id64": "2007259648626", "name": "Synuefai QF-H c13-7", "x": -453.4, "y": -60.3, "z": -496.1, "distance": 498.4 },
          { "id64": "5281198917800", "name": "Synuefai QX-M a20-0", "x": -802.4, "y": -37, "z": -852, "distance": 498.9 }
        ] } }
        """;

    [Fact]
    public async Task L_etat_envoye_est_relu_avec_l_entretien_et_les_coordonnees()
    {
        using var client = NewUser();

        await Json(await client.PutAsJsonAsync($"{Url}/state", State()));
        var carrier = Assert.Single((await Json(await client.GetAsync(Url))).EnumerateArray());

        Assert.Equal(6_500_000, carrier.GetProperty("balance").GetProperty("weeklyUpkeep").GetInt64());
        Assert.Equal(-97.96875, carrier.GetProperty("position").GetProperty("x").GetDouble());
        Assert.Equal("F1", carrier.GetProperty("commanderFid").GetString());
        var range = carrier.GetProperty("range");
        Assert.True(range.GetProperty("withHold").GetProperty("distanceLy").GetInt32() > range.GetProperty("tank").GetProperty("distanceLy").GetInt32());
    }

    [Fact]
    public async Task L_arrivee_a_bord_complete_le_saut_demande()
    {
        using var client = NewUser();
        var request = new { systemAddress = 2007259648626, systemName = "Synuefai QF-H c13-7", departsAt = "2026-12-22T21:12:10Z", cancelled = false, at = "2026-12-22T20:56:56Z" };
        var arrival = new { request.systemAddress, request.systemName, request.departsAt, request.cancelled, arrivedAt = "2026-12-22T21:13:13Z", at = "2026-12-22T21:13:13Z" };
        object WithJump(object jump) => new { commanderFid = "F1", commanderName = "Test", carrierId = 3713152768, jump };

        var requested = await Json(await client.PutAsJsonAsync($"{Url}/state", WithJump(request)));
        Assert.Equal(JsonValueKind.Null, requested.GetProperty("jump").GetProperty("arrivedAt").ValueKind);

        await Json(await client.PutAsJsonAsync($"{Url}/state", WithJump(arrival)));
        // Demande relue ensuite dans l'historique : elle n'efface pas l'arrivée.
        var replayed = await Json(await client.PutAsJsonAsync($"{Url}/state", WithJump(request)));
        Assert.Equal("2026-12-22T21:13:13Z", replayed.GetProperty("jump").GetProperty("arrivedAt").GetString());
    }

    [Fact]
    public async Task L_itineraire_avance_avec_le_carrier_puis_s_annule()
    {
        using var client = NewUser();
        var id = (await Json(await client.PutAsJsonAsync($"{Url}/state", State()))).GetProperty("id").GetInt64();

        var imported = await Json(await client.PutAsync($"{Url}/{id}/route", RouteFile()));
        Assert.Equal(0, imported.GetProperty("route").GetProperty("currentIndex").GetInt32());

        var moved = await Json(await client.PutAsJsonAsync($"{Url}/state", State(system: 2007259648626, at: "2026-12-22T21:12:10Z")));
        Assert.Equal(1, moved.GetProperty("route").GetProperty("currentIndex").GetInt32());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Url}/{id}/route")).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Json(await client.GetAsync(Url)))[0].GetProperty("route").ValueKind);
    }

    [Fact]
    public async Task Le_carrier_d_un_autre_et_un_mauvais_fichier_sont_refuses()
    {
        using var owner = NewUser();
        using var other = NewUser();
        var id = (await Json(await owner.PutAsJsonAsync($"{Url}/state", State()))).GetProperty("id").GetInt64();

        Assert.Equal(HttpStatusCode.NotFound, (await other.PutAsync($"{Url}/{id}/route", RouteFile())).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"{Url}/{id}/route")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PutAsync($"{Url}/{id}/route", RouteFile("{}"))).StatusCode);
    }

    [Fact]
    public async Task Une_route_calculee_devient_l_itineraire_du_carrier()
    {
        using var client = NewUser();
        var id = (await Json(await client.PutAsJsonAsync($"{Url}/state", State()))).GetProperty("id").GetInt64();
        object Step(long system, string name) => new { systemAddress = system, systemName = name, distanceLy = 400, isStop = true };

        var carrier = await Json(await client.PutAsJsonAsync($"{Url}/{id}/route/planned", new { steps = new[] { Step(2553081219419, "Eototari"), Step(10477373803, "Sol") } }));

        Assert.Equal(0, carrier.GetProperty("route").GetProperty("currentIndex").GetInt32());
        Assert.True(carrier.GetProperty("route").GetProperty("steps")[1].GetProperty("step").GetProperty("isStop").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{Url}/{id}/route/planned", new { steps = new[] { Step(1, "Seul") } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{Url}/{id}/route/plan", new { destinations = Array.Empty<string>() })).StatusCode);
        using var other = NewUser();
        Assert.Equal(HttpStatusCode.NotFound, (await other.PostAsJsonAsync($"{Url}/{id}/route/plan", new { destinations = new[] { "Sol" } })).StatusCode);
    }

    [Fact]
    public async Task Un_compte_en_lecture_seule_ne_peut_pas_ecrire()
    {
        using var client = NewUser("READ_ONLY");

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"{Url}/state", State())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Url)).StatusCode);
    }

    [Fact]
    public async Task Les_reglages_ont_un_defaut_et_se_modifient()
    {
        using var client = NewUser();

        var initial = await Json(await client.GetAsync($"{Url}/settings"));
        Assert.True(initial.GetProperty("balanceAlertEnabled").GetBoolean());
        Assert.Equal(6, initial.GetProperty("balanceThresholdMonths").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"{Url}/settings", new { balanceAlertEnabled = true, balanceThresholdMonths = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"{Url}/settings", new { balanceAlertEnabled = false, balanceThresholdMonths = 12 })).StatusCode);
        var changed = await Json(await client.GetAsync($"{Url}/settings"));
        Assert.False(changed.GetProperty("balanceAlertEnabled").GetBoolean());
        Assert.Equal(12, changed.GetProperty("balanceThresholdMonths").GetInt32());
    }

    [Fact]
    public async Task L_alerte_ne_part_que_sous_le_seuil_et_si_elle_est_activee()
    {
        // Instance à part : le nombre d'alertes dépend de tous les carriers connus.
        await using var isolated = new ApiWebApplicationFactory();
        HttpClient UserOf(long id)
        {
            isolated.Services.GetRequiredService<Tools.Api.IntegrationTests.Fakes.InMemoryNotificationRepository>();
            return isolated.CreateClientForUser(id, new Dictionary<string, string> { [EliteModuleCode] = "USER" });
        }
        using var low = UserOf(1);
        using var muted = UserOf(2);
        using var rich = UserOf(3);
        await Json(await low.PutAsJsonAsync($"{Url}/state", State(balance: 50_000_000)));
        await Json(await muted.PutAsJsonAsync($"{Url}/state", State(balance: 50_000_000)));
        await Json(await rich.PutAsJsonAsync($"{Url}/state", State()));
        await muted.PutAsJsonAsync($"{Url}/settings", new { balanceAlertEnabled = false, balanceThresholdMonths = 6 });

        // Notification coupée : le solde bas reste visible sur la page.
        var balance = (await Json(await muted.GetAsync(Url)))[0].GetProperty("balance");
        Assert.True(balance.GetProperty("belowThreshold").GetBoolean());
        Assert.Equal("6 mois", balance.GetProperty("thresholdDuration").GetString());
        Assert.True(balance.TryGetProperty("coveredDuration", out _));

        using var scope = isolated.Services.CreateScope();
        var sent = await scope.ServiceProvider.GetRequiredService<CarrierBalanceNotifier>().NotifyLowBalances(new DateTime(2026, 12, 24, 11, 0, 0, DateTimeKind.Utc));
        Assert.Equal(1, sent);
    }
}
