using System.Net;
using System.Net.Http.Json;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.EliteDangerous;

// Droits et validation des recherches ; seul un modérateur du module touche aux recherches système.
public sealed class SearchesTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private static readonly object NoRange = new { min = (double?)null, max = (double?)null };

    private HttpClient NewUser(long userId, string role) =>
        factory.CreateClientForUser(userId, new Dictionary<string, string> { ["ELITE_DANGEROUS"] = role });

    private static object Criteria(double radius) => new
    {
        radius, subtypes = Array.Empty<string>(), atmospheres = Array.Empty<string>(), volcanismTypes = Array.Empty<string>(),
        temperature = NoRange, gravity = NoRange, distanceToArrival = NoRange, pressure = NoRange,
    };

    private static object Search(string? name, double radius = 100) => new { name, criteria = Criteria(radius) };

    [Theory]
    [InlineData("USER", "/elite-dangerous/searches/system")]
    [InlineData("READ_ONLY", "/elite-dangerous/searches/system")]
    [InlineData("READ_ONLY", "/elite-dangerous/searches")]
    public async Task Un_role_insuffisant_ne_cree_ne_modifie_et_ne_supprime_rien(string role, string path)
    {
        using var client = NewUser(3950, role);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(path, Search("Essai"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"{path}/1", Search("Essai"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{path}/1")).StatusCode);
    }

    [Fact]
    public async Task Une_recherche_invalide_est_refusee()
    {
        using var client = NewUser(3951, "MODERATOR");

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/elite-dangerous/searches", Search(null))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/elite-dangerous/searches/system", Search("Essai", radius: 0))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/elite-dangerous/searches", new { name = "Essai", criteria = new { radius = 5 } })).StatusCode);
        // Sans système de départ.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/elite-dangerous/searches/bodies", new { criteria = Criteria(100) })).StatusCode);
    }
}
