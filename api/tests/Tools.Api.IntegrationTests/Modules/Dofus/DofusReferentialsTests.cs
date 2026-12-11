using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Types d'objets, métadonnées d'objets, classes et métiers : droits, en-tête de version, contrat JSON de l'API Java.
public sealed class DofusReferentialsTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory factory;

    public DofusReferentialsTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient Client(string role, string? gameVersionId = "3")
    {
        var client = factory.CreateClientForUser(4100, new Dictionary<string, string> { ["DOFUS"] = role });
        if (gameVersionId is not null) client.DefaultRequestHeaders.Add("X-Game-Version-Id", gameVersionId);
        return client;
    }

    [Theory]
    [InlineData("/dofus/item-types")]
    [InlineData("/dofus/item/metadata/batch?assetIds=2410")]
    [InlineData("/dofus/workshop/breeds")]
    [InlineData("/dofus/workshop/jobs")]
    public async Task Les_referentiels_refusent_un_appel_anonyme(string route)
    {
        using var response = await factory.CreateClient().GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/dofus/item-types")]
    [InlineData("/dofus/item/metadata/batch?assetIds=2410")]
    [InlineData("/dofus/workshop/breeds")]
    [InlineData("/dofus/workshop/jobs")]
    public async Task Les_referentiels_exigent_l_en_tete_de_version(string route)
    {
        using var response = await Client("USER", gameVersionId: null).GetAsync(route);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/dofus/item-types", HttpStatusCode.OK)]
    [InlineData("/dofus/item/metadata/batch?assetIds=2410", HttpStatusCode.OK)]
    [InlineData("/dofus/workshop/breeds", HttpStatusCode.Forbidden)]
    [InlineData("/dofus/workshop/jobs", HttpStatusCode.Forbidden)]
    public async Task Un_lecteur_voit_les_referentiels_mais_pas_les_classes_et_metiers_d_atelier(string route, HttpStatusCode expected)
    {
        using var response = await Client("READ_ONLY").GetAsync(route);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Les_types_d_objets_gardent_les_noms_json_de_l_api_java()
    {
        var type = Assert.Single((await Client("READ_ONLY").GetFromJsonAsync<JsonElement>("/dofus/item-types")).EnumerateArray());

        Assert.Equal(233, type.GetProperty("id").GetInt32());
        Assert.Equal(1, type.GetProperty("assetId").GetInt32());
        Assert.Equal(3, type.GetProperty("gameVersionId").GetInt32());
        Assert.Equal("Amulette", type.GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("?assetIds=2410,2411,999")]
    [InlineData("?assetIds=2410&assetIds=2411")]
    public async Task Les_metadonnees_acceptent_les_deux_formes_de_liste(string query)
    {
        var items = await Client("READ_ONLY").GetFromJsonAsync<JsonElement>($"/dofus/item/metadata/batch{query}");

        Assert.Equal([2410, 2411], items.EnumerateArray().Select(item => item.GetProperty("assetId").GetInt64()));
        var first = items[0];
        Assert.Equal(233, first.GetProperty("itemType").GetProperty("id").GetInt32());
        var image = Assert.Single(first.GetProperty("images").EnumerateArray());
        Assert.Equal("X1", image.GetProperty("resolution").GetString());
        Assert.Equal(99, image.GetProperty("iconId").GetInt64());
        Assert.Equal(10, image.GetProperty("itemId").GetInt64());
        Assert.Equal("https://cdn/99-64.png", image.GetProperty("url").GetString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?assetIds=")]
    public async Task Sans_identifiant_la_liste_est_vide(string query)
    {
        var items = await Client("READ_ONLY").GetFromJsonAsync<JsonElement>($"/dofus/item/metadata/batch{query}");

        Assert.Equal(0, items.GetArrayLength());
    }

    [Fact]
    public async Task Un_identifiant_non_numerique_est_refuse()
    {
        using var response = await Client("READ_ONLY").GetAsync("/dofus/item/metadata/batch?assetIds=12,abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ASSET_IDS_INVALID", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Les_classes_et_metiers_gardent_les_noms_json_de_l_api_java()
    {
        using var client = Client("USER");

        var breed = Assert.Single((await client.GetFromJsonAsync<JsonElement>("/dofus/workshop/breeds")).EnumerateArray());
        var job = Assert.Single((await client.GetFromJsonAsync<JsonElement>("/dofus/workshop/jobs")).EnumerateArray());

        Assert.Equal("https://cdn/Head_91-64.png", breed.GetProperty("iconUrl").GetString());
        Assert.Equal("Crâ", breed.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, job.GetProperty("iconUrl").ValueKind);
        Assert.Equal(7, job.GetProperty("id").GetInt64());
    }
}
