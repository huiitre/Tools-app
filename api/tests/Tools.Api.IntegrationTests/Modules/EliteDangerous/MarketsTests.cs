using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Marchés utiles au Powerplay : réservés aux utilisateurs du module, demandes bornées.
public sealed class MarketsTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private const string Url = "/elite-dangerous/markets";

    private HttpClient NewUser(long userId, Dictionary<string, string> modules) => factory.CreateClientForUser(userId, modules, "USER");

    [Fact]
    public async Task Sans_le_module_les_marches_sont_refuses()
    {
        using var outsider = NewUser(9711, []);

        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"{Url}/rare-goods?x=0&y=0&z=0")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"{Url}/cheap-goods-buyers?systems=1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync($"{Url}/stations?systems=1&service=PowerContact")).StatusCode);
    }

    [Fact]
    public async Task Une_position_complete_et_un_nombre_de_systemes_borne_sont_exiges()
    {
        using var user = NewUser(9712, new Dictionary<string, string> { ["ELITE_DANGEROUS"] = "READ_ONLY" });

        var rares = await user.GetFromJsonAsync<JsonElement>($"{Url}/rare-goods?x=4.5&y=0&z=0");
        Assert.Equal((4.5, 36), (rares[0].GetProperty("x").GetDouble(), rares[0].GetProperty("quantity").GetInt32()));
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}/rare-goods?x=4.5")).StatusCode);

        var buyers = await user.GetFromJsonAsync<JsonElement>($"{Url}/cheap-goods-buyers?systems=1&systems=2");
        Assert.Equal((2, 500), (buyers.GetArrayLength(), buyers[1].GetProperty("price").GetInt32()));
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}/cheap-goods-buyers")).StatusCode);
        var tooMany = string.Join('&', Enumerable.Range(1, 101).Select(id => $"systems={id}"));
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}/cheap-goods-buyers?{tooMany}")).StatusCode);

        var stations = await user.GetFromJsonAsync<JsonElement>($"{Url}/stations?systems=1&systems=2&service=PowerContact");
        Assert.Equal((2, "PowerContact"), (stations.GetArrayLength(), stations[1].GetProperty("stationName").GetString()));
        Assert.True(stations[0].GetProperty("onGround").GetBoolean());
        var inSpace = await user.GetFromJsonAsync<JsonElement>($"{Url}/stations?systems=1&service=PowerContact&inSpace=true");
        Assert.False(inSpace[0].GetProperty("onGround").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}/stations?systems=1")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}/stations?systems=1&service=Bar")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await user.GetAsync($"{Url}/stations?{tooMany}&service=PowerContact")).StatusCode);
    }
}
