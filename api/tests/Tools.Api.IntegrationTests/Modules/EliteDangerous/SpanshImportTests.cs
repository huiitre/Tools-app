using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Import Spansh : réservé aux administrateurs du module, un seul à la fois, arrêtable.
public sealed class SpanshImportTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private const string Url = "/elite-dangerous/spansh-imports";

    private HttpClient NewUser(long userId, string moduleRole) =>
        factory.CreateClientForUser(userId, new Dictionary<string, string> { ["ELITE_DANGEROUS"] = moduleRole }, "USER");

    [Fact]
    public async Task Un_moderateur_ne_peut_ni_voir_ni_lancer_ni_arreter()
    {
        using var moderator = NewUser(9601, "MODERATOR");

        Assert.Equal(HttpStatusCode.Forbidden, (await moderator.GetAsync($"{Url}/latest")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await moderator.PostAsJsonAsync(Url, new { maxAgeDays = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await moderator.DeleteAsync($"{Url}/current")).StatusCode);
    }

    [Fact]
    public async Task Un_seul_import_a_la_fois_visible_de_tous_les_administrateurs_puis_arrete()
    {
        using var admin = NewUser(9602, "ADMIN");
        using var otherAdmin = NewUser(9603, "ADMIN");

        Assert.Equal(HttpStatusCode.NoContent, (await admin.GetAsync($"{Url}/latest")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Url, new { maxAgeDays = -1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsJsonAsync(Url, new { maxAgeDays = 180 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await otherAdmin.PostAsJsonAsync(Url, new { maxAgeDays = 0 })).StatusCode);

        var running = await WaitFor(otherAdmin, import => import.GetProperty("progress").GetDouble() > 0);
        Assert.Equal(("RUNNING", 180), (running.GetProperty("status").GetString(), running.GetProperty("maxAgeDays").GetInt32()));

        Assert.Equal(HttpStatusCode.NoContent, (await otherAdmin.DeleteAsync($"{Url}/current")).StatusCode);
        var stopped = await WaitFor(admin, import => import.GetProperty("status").GetString() != "RUNNING");
        Assert.Equal("CANCELLED", stopped.GetProperty("status").GetString());

        Assert.Equal(HttpStatusCode.Accepted, (await admin.PostAsJsonAsync(Url, new { maxAgeDays = 0 })).StatusCode);
        await admin.DeleteAsync($"{Url}/current");
    }

    private static async Task<JsonElement> WaitFor(HttpClient client, Func<JsonElement, bool> isReached)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var import = await client.GetFromJsonAsync<JsonElement>($"{Url}/latest");
            if (isReached(import)) return import;
            await Task.Delay(50);
        }

        throw new TimeoutException("L'import n'a pas atteint l'état attendu.");
    }
}
