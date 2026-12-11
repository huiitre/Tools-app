using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tools.Api.IntegrationTests.Fakes;
using Tools.Api.IntegrationTests.Fixtures;
using Xunit;

namespace Tools.Api.IntegrationTests.Modules.Dofus;

// Prix HDV : droits, source des prix (saisie ou capture) et refus.
public sealed class DofusItemPricesTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    private InMemoryItemPriceRepository Prices => factory.Services.GetRequiredService<InMemoryItemPriceRepository>();

    private HttpClient Client(long userId, string dofusRole = "USER")
    {
        var client = factory.CreateClientForUser(userId, new Dictionary<string, string> { ["DOFUS"] = dofusRole });
        client.DefaultRequestHeaders.Add("X-Game-Serve-Id", "1");
        return client;
    }

    private static async Task<string?> ErrorCode(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Les_prix_refusent_un_appel_anonyme()
    {
        using var read = await factory.CreateClient().PostAsJsonAsync("/dofus/item/prices", new { itemIds = new[] { 1 } });
        using var write = await factory.CreateClient().PutAsJsonAsync("/dofus/item/prices/batch", Array.Empty<object>());

        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, write.StatusCode);
    }

    [Fact]
    public async Task Un_lecteur_lit_les_prix_mais_n_en_enregistre_pas()
    {
        using var client = Client(5300, "READ_ONLY");

        using var read = await client.PostAsJsonAsync("/dofus/item/prices", new { itemIds = new[] { 1, 2 } });
        using var write = await client.PutAsJsonAsync("/dofus/item/prices/batch", new[] { new { itemId = 1, price = 10 } });

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(2, (await read.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
    }

    [Fact]
    public async Task Un_prix_saisi_est_au_nom_de_l_utilisateur_et_un_prix_capture_au_nom_du_compte_de_capture()
    {
        using var client = Client(5301);

        using var manual = await client.PutAsJsonAsync("/dofus/item/prices/batch", new object[] { new { itemId = 3, price = 10 }, new { itemId = 3, price = 12.9 } });
        using var capture = await client.PutAsJsonAsync("/dofus/item/prices/batch?source=capture", new[] { new { itemId = 3, price = 99 } });

        Assert.Equal(HttpStatusCode.OK, manual.StatusCode);
        Assert.Equal(HttpStatusCode.OK, capture.StatusCode);
        Assert.Equal(12, Prices.PriceOf(3, 1, 5301));
        Assert.Equal(99, Prices.PriceOf(3, 1, InMemoryItemPriceRepository.CaptureUserId));
    }

    [Fact]
    public async Task Un_envoi_invalide_n_enregistre_rien()
    {
        using var client = Client(5302);

        using var badSource = await client.PutAsJsonAsync("/dofus/item/prices/batch?source=foo", new[] { new { itemId = 4, price = 1 } });
        using var noPrice = await client.PutAsJsonAsync("/dofus/item/prices/batch", new[] { new { itemId = 4 } });
        using var unknownItem = await client.PutAsJsonAsync("/dofus/item/prices/batch", new object[] { new { itemId = 4, price = 1 }, new { itemId = 500, price = 1 } });

        Assert.Equal("PRICE_SOURCE_INVALID", await ErrorCode(badSource));
        Assert.Equal("ITEM_PRICE_INVALID", await ErrorCode(noPrice));
        Assert.Equal("ITEM_NOT_FOUND", await ErrorCode(unknownItem));
        Assert.Null(Prices.PriceOf(4, 1, 5302));
    }
}
