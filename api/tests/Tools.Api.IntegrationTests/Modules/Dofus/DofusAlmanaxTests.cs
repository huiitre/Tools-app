using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Almanax : droits, abonnements et déclenchement manuel des notifications.
public sealed class DofusAlmanaxTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private HttpClient Client(long userId, string dofusRole = "USER") =>
        factory.CreateClientForUser(userId, new Dictionary<string, string> { ["DOFUS"] = dofusRole });

    private static async Task<string?> ErrorCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Theory]
    [InlineData("GET", "/dofus/almanax")]
    [InlineData("GET", "/dofus/almanax/subscriptions")]
    [InlineData("POST", "/dofus/almanax/subscriptions")]
    [InlineData("DELETE", "/dofus/almanax/subscriptions/1")]
    [InlineData("POST", "/dofus/almanax/subscriptions/admin/sync")]
    public async Task L_almanax_refuse_un_appel_anonyme(string method, string route)
    {
        using var response = await factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), route));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Un_lecteur_voit_le_calendrier_mais_ne_s_abonne_pas()
    {
        using var client = Client(5200, "READ_ONLY");

        using var calendar = await client.GetAsync("/dofus/almanax");
        using var subscribe = await client.PostAsJsonAsync("/dofus/almanax/subscriptions", new { almanaxId = 1, date = "2027-01-01" });

        Assert.Equal(HttpStatusCode.OK, calendar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, subscribe.StatusCode);
    }

    [Fact]
    public async Task Un_abonnement_par_almanax_et_par_utilisateur()
    {
        using var client = Client(5201);

        using var first = await client.PostAsJsonAsync("/dofus/almanax/subscriptions", new { almanaxId = 2, date = "2027-01-01" });
        using var again = await client.PostAsJsonAsync("/dofus/almanax/subscriptions", new { almanaxId = 2, date = "2027-01-01" });
        using var unknown = await client.PostAsJsonAsync("/dofus/almanax/subscriptions", new { almanaxId = 99, date = "2027-01-01" });
        using var noDate = await client.PostAsJsonAsync("/dofus/almanax/subscriptions", new { almanaxId = 3 });
        var mine = await client.GetFromJsonAsync<long[]>("/dofus/almanax/subscriptions");
        using var remove = await client.DeleteAsync("/dofus/almanax/subscriptions/2");
        using var removeAgain = await client.DeleteAsync("/dofus/almanax/subscriptions/2");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal("ALMANAX_ALREADY_SUBSCRIBED", await ErrorCode(again));
        Assert.Equal("ALMANAX_NOT_FOUND", await ErrorCode(unknown));
        Assert.Equal("ALMANAX_DATE_REQUIRED", await ErrorCode(noDate));
        Assert.Equal([2L], mine);
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Equal("ALMANAX_SUBSCRIPTION_NOT_FOUND", await ErrorCode(removeAgain));
    }

    [Fact]
    public async Task Seul_un_administrateur_du_module_declenche_les_notifications()
    {
        using var user = await Client(5202).PostAsync("/dofus/almanax/subscriptions/admin/sync", null);
        using var admin = await Client(5203, "ADMIN").PostAsync("/dofus/almanax/subscriptions/admin/sync", null);

        Assert.Equal(HttpStatusCode.Forbidden, user.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, admin.StatusCode);
    }
}
