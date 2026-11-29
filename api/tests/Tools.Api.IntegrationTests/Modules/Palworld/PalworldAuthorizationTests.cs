using System.Net;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Palworld;

// Éprouve ce que la reprise du module Palworld pouvait casser sans que la compilation le voie :
// le routage, la liaison des paramètres et les rôles — l'API Java les portait sur ses routes,
// l'API C# uniquement dans ses use cases.
//
// Aucun de ces cas n'atteint la base : le refus tombe avant, à la construction du use case ou à la
// liaison des paramètres.
public sealed class PalworldAuthorizationTests(ApiWebApplicationFactory factory)
    : IClassFixture<ApiWebApplicationFactory>
{
    private const string PalworldModuleCode = "PALWORLD";

    private HttpClient ClientInPalworld(string role) =>
        factory.CreateClientForUser(1, new Dictionary<string, string> { [PalworldModuleCode] = role });

    public static TheoryData<string> ReadRoutes() =>
    [
        "/palworld/pals",
        "/palworld/items",
        "/palworld/passive-skills",
        "/palworld/shop/merchants",
        "/palworld/breeding/result?parentA=1&parentB=2",
        "/palworld/breeding/parents?child=1",
        "/palworld/breeding/as-parent?pal=1",
        "/palworld/breeding/rules",
        "/palworld/tierlist",
        "/palworld/server-data/guilds",
        "/palworld/server-data/inventory",
        "/palworld/server-data/bases/9f7ef8a3-9bfa-41f7-8c28-3b8af4051389/pals",
        "/palworld/server-data/pal-instances/70fc9a02-9015-4664-987f-4d7dedf5da1f/history"
    ];

    public static TheoryData<string> SyncRoutes() =>
    [
        "/palworld/sync",
        "/palworld/tierlist/admin/sync",
        "/palworld/server-data/admin/sync"
    ];

    [Theory]
    [MemberData(nameof(ReadRoutes))]
    public async Task Une_lecture_refuse_un_appel_anonyme(string route)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(ReadRoutes))]
    public async Task Une_lecture_refuse_un_utilisateur_hors_du_module(string route)
    {
        // Rôle global élevé, mais aucun accès au module : le module prime.
        using var client = factory.CreateClientWithRole("ADMIN");

        using var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(SyncRoutes))]
    public async Task Une_synchronisation_refuse_un_utilisateur_du_module_sans_le_role_tech(string route)
    {
        // MODERATOR (3) est sous TECH (4) ; ADMIN, au-dessus, passerait.
        using var client = ClientInPalworld("MODERATOR");

        using var response = await client.PostAsync(route, null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(SyncRoutes))]
    public async Task Une_synchronisation_refuse_un_appel_anonyme(string route)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(route, null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/palworld/breeding/result?parentB=2")]
    [InlineData("/palworld/breeding/result?parentA=x&parentB=2")]
    [InlineData("/palworld/breeding/parents")]
    [InlineData("/palworld/breeding/as-parent")]
    [InlineData("/palworld/server-data/bases/pas-un-uuid/pals")]
    [InlineData("/palworld/server-data/pal-instances/pas-un-uuid/history")]
    public async Task Un_parametre_absent_ou_mal_forme_rend_400(string route)
    {
        using var client = ClientInPalworld("READ_ONLY");

        using var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Un_sexe_inconnu_rend_400()
    {
        using var client = ClientInPalworld("READ_ONLY");

        using var response = await client.GetAsync("/palworld/breeding/result?parentA=1&parentB=2&genderA=Other");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
