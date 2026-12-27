using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Health.WeightLogs.Application.Views;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Health;

// Contrat HTTP des pesées, droits et cloisonnement entre utilisateurs.
public sealed class WeightLogsTests : IClassFixture<ApiWebApplicationFactory>
{
    private const string HealthModuleCode = "HEALTH";

    private readonly ApiWebApplicationFactory factory;
    private static long nextUserId = 3000;

    public WeightLogsTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient NewUser(string role = "USER") =>
        factory.CreateClientForUser(
            Interlocked.Increment(ref nextUserId),
            new Dictionary<string, string> { [HealthModuleCode] = role });

    private static async Task<List<WeightLogView>> List(HttpClient client) =>
        (await client.GetFromJsonAsync<List<WeightLogView>>("/weight-logs"))!;

    private static async Task<string?> ReadCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Les_pesees_refusent_un_appel_anonyme()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/weight-logs");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Un_utilisateur_sans_le_module_est_refuse()
    {
        using var client = factory.CreateClientForUser(2999);

        using var response = await client.GetAsync("/weight-logs");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task La_creation_renvoie_201_et_le_json_garde_les_noms_de_l_api_java()
    {
        using var client = NewUser();

        using var created = await client.PostAsJsonAsync("/weight-logs",
            new { weight = 83.5m, notes = "matin", logDate = "2026-12-10T08:00:00+01:00" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Empty(await created.Content.ReadAsByteArrayAsync());
        var json = await client.GetFromJsonAsync<JsonElement>("/weight-logs");
        var weightLog = Assert.Single(json.EnumerateArray());
        Assert.True(weightLog.GetProperty("id").GetInt64() > 0);
        Assert.Equal(83.5m, weightLog.GetProperty("weight").GetDecimal());
        Assert.Equal("matin", weightLog.GetProperty("notes").GetString());
        Assert.Equal(DateTimeOffset.Parse("2026-12-10T07:00:00Z"), weightLog.GetProperty("logDate").GetDateTimeOffset());
    }

    [Fact]
    public async Task Les_pesees_sont_triees_de_la_plus_recente_a_la_plus_ancienne()
    {
        using var client = NewUser();
        await client.PostAsJsonAsync("/weight-logs", new { weight = 80, logDate = "2026-01-01T08:00:00Z" });
        await client.PostAsJsonAsync("/weight-logs", new { weight = 81, logDate = "2026-03-01T08:00:00Z" });
        await client.PostAsJsonAsync("/weight-logs", new { weight = 82, logDate = "2026-02-01T08:00:00Z" });

        Assert.Equal([81m, 82m, 80m], (await List(client)).Select(weightLog => weightLog.Weight));
    }

    [Theory]
    [InlineData("{}", "WEIGHT_REQUIRED")]
    [InlineData("""{"weight":0}""", "WEIGHT_MUST_BE_POSITIVE")]
    [InlineData("""{"weight":-2}""", "WEIGHT_MUST_BE_POSITIVE")]
    [InlineData("""{"weight":80,"waistCm":0}""", "WAIST_MUST_BE_POSITIVE")]
    public async Task Une_pesee_invalide_est_refusee_avec_son_code(string body, string code)
    {
        using var client = NewUser();

        using var response = await client.PostAsync(
            "/weight-logs", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, await ReadCode(response));
    }

    [Fact]
    public async Task La_modification_est_partielle()
    {
        using var client = NewUser();
        await client.PostAsJsonAsync("/weight-logs", new { weight = 83, notes = "soir", logDate = "2026-12-10T20:30:00Z" });
        var weightLog = Assert.Single(await List(client));

        using var response = await client.PatchAsJsonAsync($"/weight-logs/{weightLog.Id}", new { weight = 82.4m });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(weightLog with { Weight = 82.4m }, Assert.Single(await List(client)));
    }

    [Fact]
    public async Task Le_tour_de_taille_se_saisit_se_garde_et_s_efface()
    {
        using var client = NewUser();
        await client.PostAsJsonAsync("/weight-logs", new { weight = 83, waistCm = 95.5m });
        var weightLog = Assert.Single(await List(client));
        Assert.Equal(95.5m, weightLog.WaistCm);

        await client.PatchAsJsonAsync($"/weight-logs/{weightLog.Id}", new { weight = 82 });
        Assert.Equal(95.5m, Assert.Single(await List(client)).WaistCm);

        using var cleared = await client.PatchAsJsonAsync($"/weight-logs/{weightLog.Id}", new { clearWaist = true });
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        Assert.Null(Assert.Single(await List(client)).WaistCm);
    }

    [Fact]
    public async Task La_pesee_d_un_autre_est_introuvable()
    {
        using var owner = NewUser();
        using var other = NewUser();
        await owner.PostAsJsonAsync("/weight-logs", new { weight = 83 });
        var weightLog = Assert.Single(await List(owner));

        using var update = await other.PatchAsJsonAsync($"/weight-logs/{weightLog.Id}", new { weight = 70 });
        using var delete = await other.DeleteAsync($"/weight-logs/{weightLog.Id}");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal("WEIGHT_LOG_NOT_FOUND", await ReadCode(update));
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Empty(await List(other));
        Assert.Equal(weightLog, Assert.Single(await List(owner)));
    }

    [Fact]
    public async Task La_suppression_retire_la_pesee()
    {
        using var client = NewUser();
        await client.PostAsJsonAsync("/weight-logs", new { weight = 83 });
        var weightLog = Assert.Single(await List(client));

        using var response = await client.DeleteAsync($"/weight-logs/{weightLog.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await List(client));
    }
}
