using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tools.Api.IntegrationTests.Fakes;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Dofus.Catalogue.Application.Ports;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Catalogue : droits, en-tête de serveur, pagination et contrat JSON de l'API Java.
public sealed class DofusCatalogueTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory factory;

    public DofusCatalogueTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient Client(string? dofusRole = "READ_ONLY", string? gameServerId = "1")
    {
        var modules = dofusRole is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["DOFUS"] = dofusRole };
        var client = factory.CreateClientForUser(4200, modules);
        if (gameServerId is not null) client.DefaultRequestHeaders.Add("X-Game-Serve-Id", gameServerId);
        return client;
    }

    private static async Task<string?> ErrorCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Theory]
    [InlineData("/dofus/catalogue/search")]
    [InlineData("/dofus/catalogue/columns")]
    [InlineData("/dofus/catalogue/item/1/recipe")]
    public async Task Le_catalogue_refuse_un_appel_anonyme(string route)
    {
        using var response = await factory.CreateClient().GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Les_colonnes_demandent_un_role_global_et_pas_le_module_dofus()
    {
        using var client = factory.CreateClientForUser(4200, new Dictionary<string, string>(), "USER");

        var columns = await client.GetFromJsonAsync<JsonElement>("/dofus/catalogue/columns");

        Assert.Equal(14, columns.GetArrayLength());
        Assert.Equal("id", columns[0].GetProperty("key").GetString());
        Assert.True(columns[0].GetProperty("userToggle").GetBoolean());
        Assert.Equal(90, columns[0].GetProperty("maxSize").GetInt32());
    }

    [Theory]
    [InlineData("/dofus/catalogue/search")]
    [InlineData("/dofus/catalogue/item/1/recipe")]
    public async Task La_recherche_et_les_recettes_demandent_le_module_dofus(string route)
    {
        using var response = await Client(dofusRole: null).GetAsync(route);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/dofus/catalogue/search")]
    [InlineData("/dofus/catalogue/item/1/recipe")]
    public async Task Le_serveur_est_obligatoire_et_doit_exister(string route)
    {
        using var missing = await Client(gameServerId: null).GetAsync(route);
        using var unknown = await Client(gameServerId: "999").GetAsync(route);

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("GAME_SERVER_NOT_FOUND", await ErrorCode(unknown));
    }

    [Fact]
    public async Task La_pagination_suit_les_regles_de_l_api_java()
    {
        using var client = Client();

        var first = await client.GetFromJsonAsync<JsonElement>("/dofus/catalogue/search?page=0&pageSize=0");
        var middle = await client.GetFromJsonAsync<JsonElement>("/dofus/catalogue/search?page=2&pageSize=20");
        var last = await client.GetFromJsonAsync<JsonElement>("/dofus/catalogue/search?page=3&pageSize=20");

        Assert.Equal((1, 20, 45L), (first.GetProperty("page").GetInt32(), first.GetProperty("pageSize").GetInt32(), first.GetProperty("total").GetInt64()));
        Assert.Equal(JsonValueKind.Null, first.GetProperty("previousPage").ValueKind);
        Assert.Equal(3, first.GetProperty("lastPage").GetInt32());
        Assert.Equal((1, 3, 3), (middle.GetProperty("previousPage").GetInt32(), middle.GetProperty("nextPage").GetInt32(), middle.GetProperty("lastPage").GetInt32()));
        Assert.Equal(5, last.GetProperty("items").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, last.GetProperty("nextPage").ValueKind);
        Assert.Equal(JsonValueKind.Null, last.GetProperty("lastPage").ValueKind);
        Assert.Equal(14, last.GetProperty("columns").GetArrayLength());
    }

    [Fact]
    public async Task La_recherche_normalise_ses_parametres()
    {
        using var client = Client();
        var repository = factory.Services.GetRequiredService<InMemoryCatalogueRepository>();

        await client.GetAsync("/dofus/catalogue/search?q=%20%20&pageSize=500&sort=level&dir=DESC");

        Assert.Equal(new(null, 1, 100, "level", true), repository.LastQuery);
    }

    [Theory]
    [InlineData("desc")]
    [InlineData("xyz")]
    public async Task Le_sens_de_tri_est_ASC_ou_DESC(string dir)
    {
        using var response = await Client().GetAsync($"/dofus/catalogue/search?dir={dir}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("SORT_DIRECTION_INVALID", await ErrorCode(response));
    }

    [Fact]
    public async Task Une_recette_garde_les_noms_json_de_l_api_java()
    {
        using var client = Client();

        var ingredient = Assert.Single((await client.GetFromJsonAsync<JsonElement>("/dofus/catalogue/item/1/recipe")).EnumerateArray());
        var none = await client.GetFromJsonAsync<JsonElement>("/dofus/catalogue/item/99/recipe");

        Assert.Equal(1, ingredient.GetProperty("parentItemId").GetInt64());
        Assert.Equal(3, ingredient.GetProperty("quantity").GetInt64());
        Assert.False(ingredient.GetProperty("hasRecipe").GetBoolean());
        Assert.Equal("Amulette", ingredient.GetProperty("type").GetProperty("name").GetString());
        var zone = Assert.Single(ingredient.GetProperty("farmZones").EnumerateArray());
        Assert.True(zone.GetProperty("primary").GetBoolean());
        Assert.Equal(1, zone.GetProperty("subarea").GetProperty("areaId").GetInt64());
        Assert.False(zone.GetProperty("monsters")[0].GetProperty("boss").GetBoolean());
        Assert.Equal(0, none.GetArrayLength());
    }

    [Fact]
    public async Task Un_objet_de_la_recherche_n_a_ni_parent_ni_quantite()
    {
        var item = (await Client().GetFromJsonAsync<JsonElement>("/dofus/catalogue/search"))
            .GetProperty("items")[0];

        Assert.Equal(JsonValueKind.Null, item.GetProperty("parentItemId").ValueKind);
        Assert.Equal(JsonValueKind.Null, item.GetProperty("quantity").ValueKind);
        Assert.Equal(JsonValueKind.Null, item.GetProperty("farmZones").ValueKind);
        Assert.Equal(JsonValueKind.Array, item.GetProperty("images").ValueKind);
    }
}
