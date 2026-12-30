using System.Net;
using System.Net.Http.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Droits et validation des projets de vaisseau.
public sealed class OutfittingTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private HttpClient NewUser(long userId, string role) =>
        factory.CreateClientForUser(userId, new Dictionary<string, string> { ["ELITE_DANGEROUS"] = role });

    private static object Build(string? name) => new { commanderFid = "F1", name, ship = "type9", modules = Array.Empty<object>() };

    [Fact]
    public async Task Un_lecteur_ne_modifie_aucun_projet()
    {
        using var client = NewUser(3900, "READ_ONLY");

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/elite-dangerous/outfitting/builds", Build("Essai"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/elite-dangerous/outfitting/builds/1", Build("Essai"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync("/elite-dangerous/outfitting/builds/1")).StatusCode);
    }

    [Fact]
    public async Task Un_projet_sans_nom_est_refuse()
    {
        using var client = NewUser(3901, "USER");

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/elite-dangerous/outfitting/builds", Build(null))).StatusCode);
    }

    [Fact]
    public async Task Chercher_des_stations_demande_au_moins_un_module()
    {
        using var client = NewUser(3902, "READ_ONLY");

        var request = new { modules = Array.Empty<string>(), x = 0, y = 0, z = 0, refresh = false };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/elite-dangerous/outfitting/module-sellers", request)).StatusCode);
    }
}
