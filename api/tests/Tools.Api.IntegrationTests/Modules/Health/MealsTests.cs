using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Health.Meals.Application.Views;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Health;

// Contrat HTTP des repas, droits et cloisonnement entre utilisateurs.
public sealed class MealsTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 4000;

    public MealsTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser() =>
        factory.CreateClientForUser(
            Interlocked.Increment(ref nextUserId),
            new Dictionary<string, string> { ["HEALTH"] = "USER" });

    private static async Task<List<MealView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<MealView>>("/meals"))!;

    private static async Task<string?> ReadCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Un_utilisateur_sans_le_module_est_refuse()
    {
        using var client = factory.CreateClientForUser(3999);

        using var response = await client.GetAsync("/meals");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Les_repas_sont_rendus_du_plus_recent_au_plus_ancien()
    {
        using var client = NewUser();
        using var created = await client.PostAsJsonAsync("/meals", new { eatenOn = "2026-12-26", moment = "SOIR", description = " Raclette " });
        await client.PostAsJsonAsync("/meals", new { eatenOn = "2026-12-27", moment = "MIDI", description = "Pâtes" });
        await client.PostAsJsonAsync("/meals", new { eatenOn = "2026-12-26", moment = "MIDI", description = "Riz" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var json = await client.GetFromJsonAsync<JsonElement>("/meals");
        Assert.Equal("2026-12-27", json[0].GetProperty("eatenOn").GetString());
        Assert.Equal("MIDI", json[0].GetProperty("moment").GetString());
        Assert.Equal(["Pâtes", "Raclette", "Riz"], (await List(client)).Select(meal => meal.Description));
    }

    [Theory]
    [InlineData("""{"moment":"MIDI","description":"Riz"}""", "MEAL_DATE_REQUIRED")]
    [InlineData("""{"eatenOn":"2026-12-27","description":"Riz"}""", "MEAL_MOMENT_REQUIRED")]
    [InlineData("""{"eatenOn":"2026-12-27","moment":"MATIN","description":"Riz"}""", "MEAL_MOMENT_INVALID")]
    [InlineData("""{"eatenOn":"2026-12-27","moment":"MIDI","description":"  "}""", "MEAL_DESCRIPTION_REQUIRED")]
    public async Task Un_repas_invalide_est_refuse_avec_son_code(string body, string code)
    {
        using var client = NewUser();

        using var response = await client.PostAsync("/meals", new StringContent(body, Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await ReadCode(response));
    }

    [Fact]
    public async Task Un_texte_trop_long_est_refuse()
    {
        using var client = NewUser();

        using var response = await client.PostAsJsonAsync("/meals", new { eatenOn = "2026-12-27", moment = "MIDI", description = new string('a', 501) });

        Assert.Equal("MEAL_DESCRIPTION_TOO_LONG", await ReadCode(response));
    }

    [Fact]
    public async Task La_modification_est_partielle_et_la_suppression_retire_le_repas()
    {
        using var client = NewUser();
        await client.PostAsJsonAsync("/meals", new { eatenOn = "2026-12-27", moment = "MIDI", description = "Riz" });
        var meal = Assert.Single(await List(client));

        using var update = await client.PatchAsJsonAsync($"/meals/{meal.Id}", new { moment = "SOIR" });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Equal(meal with { Moment = "SOIR" }, Assert.Single(await List(client)));

        using var delete = await client.DeleteAsync($"/meals/{meal.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty(await List(client));
    }

    [Fact]
    public async Task Le_repas_d_un_autre_est_introuvable()
    {
        using var owner = NewUser();
        using var other = NewUser();
        await owner.PostAsJsonAsync("/meals", new { eatenOn = "2026-12-27", moment = "MIDI", description = "Riz" });
        var meal = Assert.Single(await List(owner));

        using var update = await other.PatchAsJsonAsync($"/meals/{meal.Id}", new { description = "Rien" });
        using var delete = await other.DeleteAsync($"/meals/{meal.Id}");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal("MEAL_NOT_FOUND", await ReadCode(update));
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(meal, Assert.Single(await List(owner)));
    }
}
