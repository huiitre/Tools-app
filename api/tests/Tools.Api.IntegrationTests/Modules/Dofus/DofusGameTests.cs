using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Tools.Api.Modules.Dofus.Game.Application.Views;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Versions du jeu et serveurs : contrat JSON de l'API Java, droits du module.
public sealed class DofusGameTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory factory;

    public DofusGameTests(ApiWebApplicationFactory factory) => this.factory = factory;

    private HttpClient Reader() =>
        factory.CreateClientForUser(4001, new Dictionary<string, string> { ["DOFUS"] = "READ_ONLY" });

    [Fact]
    public async Task Les_versions_refusent_un_appel_anonyme()
    {
        using var response = await factory.CreateClient().GetAsync("/dofus/game-versions");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Un_utilisateur_sans_le_module_est_refuse()
    {
        using var response = await factory.CreateClientForUser(4000).GetAsync("/dofus/game-versions");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Un_lecteur_voit_les_versions_avec_les_noms_json_de_l_api_java()
    {
        var json = await Reader().GetFromJsonAsync<JsonElement>("/dofus/game-versions");

        var first = json.EnumerateArray().First();
        Assert.Equal(1, first.GetProperty("id").GetInt32());
        Assert.Equal("Dofus Retro", first.GetProperty("name").GetString());
        Assert.Equal("retro", first.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Les_serveurs_sont_ceux_de_la_version_de_l_en_tete()
    {
        using var client = Reader();
        client.DefaultRequestHeaders.Add("X-Game-Version-Id", "3");

        var servers = await client.GetFromJsonAsync<List<GameServerView>>("/dofus/game-servers");

        Assert.Equal(["salar", "brial"], servers!.Select(server => server.Code));
    }

    [Fact]
    public async Task Les_serveurs_exigent_l_en_tete_de_version()
    {
        using var response = await Reader().GetAsync("/dofus/game-servers");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
