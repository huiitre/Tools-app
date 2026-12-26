using System.Net;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// Appel d'une base de la galaxie : JSON lu, null si elle ne connaît pas ce qui est demandé (404 en GET, 400 en POST),
// toute autre panne en GalaxySourceUnavailableException.
internal static class GalaxyHttp
{
    // described : statut d'erreur dont la source explique la cause en JSON, rendu comme une réponse normale.
    public static Task<JsonDocument?> GetJson(
        HttpClient httpClient, string url, string source, CancellationToken cancellationToken, HttpStatusCode? described = null) =>
        ReadJson(() => httpClient.GetAsync(url, cancellationToken), HttpStatusCode.NotFound, source, cancellationToken, described);

    public static Task<JsonDocument?> PostJson(HttpClient httpClient, string url, HttpContent content, string source, CancellationToken cancellationToken) =>
        ReadJson(() => httpClient.PostAsync(url, content, cancellationToken), HttpStatusCode.BadRequest, source, cancellationToken);

    private static async Task<JsonDocument?> ReadJson(
        Func<Task<HttpResponseMessage>> send, HttpStatusCode unknown, string source, CancellationToken cancellationToken,
        HttpStatusCode? described = null)
    {
        try
        {
            using var response = await send();
            if (response.StatusCode == unknown) return null;
            if (!response.IsSuccessStatusCode && response.StatusCode != described)
                throw new GalaxySourceUnavailableException(source, $"réponse {(int)response.StatusCode}");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        }
        catch (Exception error) when (error is HttpRequestException or JsonException
                                      || error is TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new GalaxySourceUnavailableException(source, error.Message);
        }
    }
}
