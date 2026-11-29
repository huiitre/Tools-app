using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Palworld.Common.Infrastructure;

// Lit les fichiers publiés par l'extracteur Palworld sur le CDN des assets.
public sealed class PalworldAssetsReader(HttpClient httpClient)
{
    public async Task<JsonElement> Read(string fileName) =>
        await TryRead(fileName)
        ?? throw AppException.Unavailable(
            "PALWORLD_ASSET_UNAVAILABLE",
            $"Le fichier {fileName} est introuvable.");

    // Null quand le fichier n'existe pas : réservé aux fichiers facultatifs de l'extracteur.
    public async Task<JsonElement?> TryRead(string fileName)
    {
        try
        {
            using var response = await httpClient.GetAsync(fileName);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();

            var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
            return payload.Clone();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw AppException.Unavailable(
                "PALWORLD_ASSET_UNAVAILABLE",
                $"Le fichier {fileName} est indisponible : {exception.Message}");
        }
        catch (JsonException exception)
        {
            throw AppException.Unavailable(
                "PALWORLD_ASSET_INVALID",
                $"Le fichier {fileName} est illisible : {exception.Message}");
        }
    }
}
