using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Synchronisation : réservée au rôle TECH du module ; la version est contrôlée avant toute lecture des fichiers.
public sealed class DofusSyncTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task La_synchronisation_refuse_un_appel_anonyme()
    {
        using var response = await factory.CreateClient().PostAsync("/dofus/3/sync", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task La_synchronisation_refuse_un_membre_du_module_sous_le_role_tech()
    {
        using var client = factory.CreateClientForUser(5400, new Dictionary<string, string> { ["DOFUS"] = "MODERATOR" });

        using var response = await client.PostAsync("/dofus/3/sync", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Une_version_inconnue_est_introuvable()
    {
        using var client = factory.CreateClientForUser(5401, new Dictionary<string, string> { ["DOFUS"] = "TECH" });

        using var response = await client.PostAsync("/dofus/999/sync", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("GAME_VERSION_NOT_FOUND", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
}
