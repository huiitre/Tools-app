using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Ateliers et tags : droits, version du jeu, propriété et règles de nommage.
public sealed class DofusWorkshopsTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory factory;

    public DofusWorkshopsTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient Client(long userId, string? dofusRole = "USER", string? gameVersionId = "3")
    {
        var modules = dofusRole is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["DOFUS"] = dofusRole };
        var client = factory.CreateClientForUser(userId, modules);
        if (gameVersionId is not null) client.DefaultRequestHeaders.Add("X-Game-Version-Id", gameVersionId);
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> ErrorCode(HttpResponseMessage response) =>
        (await Json(response)).GetProperty("code").GetString();

    private static async Task<long> CreateWorkshop(HttpClient client, string name)
    {
        using var response = await client.PostAsJsonAsync("/dofus/workshops", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Json(response)).GetProperty("id").GetInt64();
    }

    [Theory]
    [InlineData("/dofus/workshops")]
    [InlineData("/dofus/workshop/tags")]
    public async Task Les_ateliers_refusent_un_appel_anonyme(string route)
    {
        using var response = await factory.CreateClient().GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("READ_ONLY")]
    [InlineData(null)]
    public async Task Les_ateliers_demandent_le_role_user_du_module(string? dofusRole)
    {
        using var response = await Client(5100, dofusRole).GetAsync("/dofus/workshops");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task La_version_du_jeu_est_obligatoire_et_doit_exister_a_la_creation()
    {
        using var missing = await Client(5101, gameVersionId: null).GetAsync("/dofus/workshops");
        using var unknown = await Client(5101, gameVersionId: "999").PostAsJsonAsync("/dofus/workshops", new { name = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal("GAME_VERSION_NOT_FOUND", await ErrorCode(unknown));
    }

    [Fact]
    public async Task Un_atelier_cree_est_actif_non_epingle_et_vide()
    {
        using var client = Client(5102);
        using var response = await client.PostAsJsonAsync("/dofus/workshops", new { name = "Panoplie " });
        var workshop = await Json(response);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Panoplie ", workshop.GetProperty("name").GetString());
        Assert.True(workshop.GetProperty("active").GetBoolean());
        Assert.False(workshop.GetProperty("pinned").GetBoolean());
        Assert.Equal(0, workshop.GetProperty("items").GetArrayLength());
    }

    [Theory]
    [InlineData("   ", "WORKSHOP_NAME_REQUIRED")]
    [InlineData("1234567890123456789012345678901", "WORKSHOP_NAME_TOO_LONG")]
    public async Task Le_nom_d_atelier_est_valide(string name, string code)
    {
        using var response = await Client(5103).PostAsJsonAsync("/dofus/workshops", new { name });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await ErrorCode(response));
    }

    [Fact]
    public async Task Deux_ateliers_d_une_version_ne_portent_pas_le_meme_nom()
    {
        using var client = Client(5104);
        var first = await CreateWorkshop(client, "A");
        var second = await CreateWorkshop(client, "B");

        using var duplicate = await client.PostAsJsonAsync("/dofus/workshops", new { name = "A" });
        using var rename = await client.PatchAsJsonAsync($"/dofus/workshops/{second}", new { name = "A" });
        using var otherVersion = await Client(5104, gameVersionId: "1").PostAsJsonAsync("/dofus/workshops", new { name = "A" });
        using var sameName = await client.PatchAsJsonAsync($"/dofus/workshops/{first}", new { name = "A" });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("WORKSHOP_NAME_TAKEN", await ErrorCode(rename));
        Assert.Equal(HttpStatusCode.Created, otherVersion.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sameName.StatusCode);
    }

    [Fact]
    public async Task Modifier_garde_actif_et_epingle_s_ils_sont_absents()
    {
        using var client = Client(5105);
        var id = await CreateWorkshop(client, "A");

        await client.PatchAsJsonAsync($"/dofus/workshops/{id}", new { name = "A", pinned = true });
        using var response = await client.PatchAsJsonAsync($"/dofus/workshops/{id}", new { name = "B", active = false });
        var workshop = await Json(response);

        Assert.Equal("B", workshop.GetProperty("name").GetString());
        Assert.False(workshop.GetProperty("active").GetBoolean());
        Assert.True(workshop.GetProperty("pinned").GetBoolean());
    }

    [Fact]
    public async Task L_atelier_d_un_autre_est_lisible_mais_pas_modifiable()
    {
        using var owner = Client(5106);
        using var other = Client(5107);
        var id = await CreateWorkshop(owner, "A");

        var detail = await other.GetFromJsonAsync<JsonElement>($"/dofus/workshops/{id}");
        var ownDetail = await owner.GetFromJsonAsync<JsonElement>($"/dofus/workshops/{id}");
        using var update = await other.PatchAsJsonAsync($"/dofus/workshops/{id}", new { name = "B" });
        using var delete = await other.DeleteAsync($"/dofus/workshops/{id}");
        using var addTags = await other.PostAsJsonAsync($"/dofus/workshops/{id}/tags", new[] { 1L });

        Assert.False(detail.GetProperty("owner").GetBoolean());
        Assert.True(ownDetail.GetProperty("owner").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal("WORKSHOP_NOT_FOUND", await ErrorCode(delete));
        Assert.Equal(HttpStatusCode.NotFound, addTags.StatusCode);
    }

    [Fact]
    public async Task Le_detail_d_un_atelier_d_une_autre_version_est_introuvable()
    {
        var id = await CreateWorkshop(Client(5108), "A");

        using var response = await Client(5108, gameVersionId: "1").GetAsync($"/dofus/workshops/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Les_ateliers_sont_listes_epingles_d_abord_puis_par_nom()
    {
        using var client = Client(5109);
        await CreateWorkshop(client, "C");
        var b = await CreateWorkshop(client, "B");
        await CreateWorkshop(client, "A");
        await client.PatchAsJsonAsync($"/dofus/workshops/{b}", new { name = "B", pinned = true });

        var workshops = await client.GetFromJsonAsync<JsonElement>("/dofus/workshops");

        Assert.Equal(["B", "A", "C"], workshops.EnumerateArray().Select(w => w.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task Supprimer_un_atelier_le_retire_de_la_liste()
    {
        using var client = Client(5110);
        var id = await CreateWorkshop(client, "A");

        using var delete = await client.DeleteAsync($"/dofus/workshops/{id}");
        using var again = await client.DeleteAsync($"/dofus/workshops/{id}");
        var workshops = await client.GetFromJsonAsync<JsonElement>("/dofus/workshops");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(0, workshops.GetArrayLength());
    }

    [Fact]
    public async Task Un_tag_est_nettoye_et_sa_couleur_validee()
    {
        using var client = Client(5111);

        using var created = await client.PostAsJsonAsync("/dofus/workshop/tags", new { name = " Feu ", color = "#A1b2C3" });
        using var badColor = await client.PostAsJsonAsync("/dofus/workshop/tags", new { name = "Eau", color = "red" });
        using var duplicate = await client.PostAsJsonAsync("/dofus/workshop/tags", new { name = "Feu", color = "#fff" });
        var tag = await Json(created);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("Feu", tag.GetProperty("name").GetString());
        Assert.Equal("WORKSHOP_TAG_COLOR_INVALID", await ErrorCode(badColor));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Les_tags_se_posent_se_retirent_et_partent_avec_leur_suppression()
    {
        using var client = Client(5112);
        var workshopId = await CreateWorkshop(client, "A");
        using var created = await client.PostAsJsonAsync("/dofus/workshop/tags", new { name = "Feu", color = "#fff" });
        var tagId = (await Json(created)).GetProperty("id").GetInt64();
        using var foreignTag = await Client(5113).PostAsJsonAsync("/dofus/workshop/tags", new { name = "Autre", color = "#000" });
        var foreignTagId = (await Json(foreignTag)).GetProperty("id").GetInt64();

        async Task<long[]> WorkshopTags() => (await client.GetFromJsonAsync<JsonElement>("/dofus/workshops"))[0]
            .GetProperty("tags").EnumerateArray().Select(t => t.GetProperty("id").GetInt64()).ToArray();

        using var add = await client.PostAsJsonAsync($"/dofus/workshops/{workshopId}/tags", new[] { tagId, tagId, foreignTagId });
        Assert.Equal(HttpStatusCode.NoContent, add.StatusCode);
        Assert.Equal([tagId], await WorkshopTags());

        using var remove = await client.DeleteAsync($"/dofus/workshops/{workshopId}/tags/{tagId}");
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Empty(await WorkshopTags());

        await client.PostAsJsonAsync($"/dofus/workshops/{workshopId}/tags", new[] { tagId });
        using var delete = await client.DeleteAsync($"/dofus/workshop/tags/{tagId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty(await WorkshopTags());
    }

    [Fact]
    public async Task Le_tag_d_un_autre_est_introuvable()
    {
        using var created = await Client(5114).PostAsJsonAsync("/dofus/workshop/tags", new { name = "Feu", color = "#fff" });
        var tagId = (await Json(created)).GetProperty("id").GetInt64();
        using var other = Client(5115);

        using var update = await other.PatchAsJsonAsync($"/dofus/workshop/tags/{tagId}", new { name = "Eau", color = "#000" });
        using var delete = await other.DeleteAsync($"/dofus/workshop/tags/{tagId}");
        var tags = await other.GetFromJsonAsync<JsonElement>("/dofus/workshop/tags");

        Assert.Equal("WORKSHOP_TAG_NOT_FOUND", await ErrorCode(update));
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(0, tags.GetArrayLength());
    }

    [Theory]
    [InlineData("GET", "/dofus/workshops/1/items/search")]
    [InlineData("POST", "/dofus/workshops/1/items")]
    [InlineData("PATCH", "/dofus/workshops/1/items/1/quantity/2")]
    [InlineData("POST", "/dofus/workshops/1/items/1/ingredients/1/craft")]
    [InlineData("DELETE", "/dofus/workshops/1/ingredients/1/crafted")]
    [InlineData("PATCH", "/dofus/workshops/1/ingredients/1/obtained/1")]
    public async Task Les_objets_d_atelier_refusent_un_appel_anonyme(string method, string route)
    {
        using var response = await factory.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(method), route));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Les_objets_de_l_atelier_d_un_autre_sont_introuvables()
    {
        var id = await CreateWorkshop(Client(5116), "A");
        using var other = Client(5117);

        using var add = await other.PostAsJsonAsync($"/dofus/workshops/{id}/items", new[] { 1L });
        using var quantity = await other.PatchAsync($"/dofus/workshops/{id}/items/1/quantity/2", null);
        using var craft = await other.PostAsync($"/dofus/workshops/{id}/items/1/ingredients/1/craft", null);
        using var uncraft = await other.DeleteAsync($"/dofus/workshops/{id}/ingredients/1/crafted");
        using var obtained = await other.PatchAsync($"/dofus/workshops/{id}/ingredients/1/obtained/1", null);
        using var delete = await other.DeleteAsync($"/dofus/workshops/{id}/items/1");

        foreach (var response in new[] { add, quantity, craft, uncraft, obtained, delete })
            Assert.Equal("WORKSHOP_NOT_FOUND", await ErrorCode(response));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task La_quantite_d_un_objet_est_positive(int quantity)
    {
        using var response = await Client(5118).PatchAsync($"/dofus/workshops/1/items/1/quantity/{quantity}", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("WORKSHOP_ITEM_QUANTITY_INVALID", await ErrorCode(response));
    }

    [Fact]
    public async Task La_recherche_d_objets_exige_une_version_connue()
    {
        using var missing = await Client(5119, gameVersionId: null).GetAsync("/dofus/workshops/1/items/search?query=a");
        using var unknown = await Client(5119, gameVersionId: "999").GetAsync("/dofus/workshops/1/items/search?query=a");

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("GAME_VERSION_NOT_FOUND", await ErrorCode(unknown));
    }
}

