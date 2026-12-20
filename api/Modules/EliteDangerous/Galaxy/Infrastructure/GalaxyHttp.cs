using System.Net;
using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;

// Appel GET d'une base de la galaxie : JSON lu, null sur 404, toute autre panne en GalaxySourceUnavailableException.
internal static class GalaxyHttp
{
    public static async Task<JsonDocument?> GetJson(HttpClient httpClient, string url, string source, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode)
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
