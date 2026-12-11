using System.Net;
using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Sync.Infrastructure;

// Fichiers de l'extracteur Dofus sur le CDN des assets (chemins relatifs à tools_dofus/).
public sealed class DofusAssetsReader(HttpClient httpClient)
{
    public async Task<JsonDocument> Read(string path)
    {
        try
        {
            using var response = await httpClient.GetAsync(path, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync();
            return await JsonDocument.ParseAsync(stream);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw AppException.Unavailable("DOFUS_ASSET_UNAVAILABLE", $"Le fichier {path} est indisponible : {exception.Message}");
        }
        catch (JsonException exception)
        {
            throw AppException.Unavailable("DOFUS_ASSET_INVALID", $"Le fichier {path} est illisible : {exception.Message}");
        }
    }

    // 404 = absent ; une erreur qui persiste après trois essais interrompt la synchro plutôt que d'effacer des images à tort.
    public async Task<bool> Exists(string path)
    {
        const int attempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var response = await httpClient.SendAsync(new HttpRequestMessage(HttpMethod.Head, path));
                if (response.StatusCode == HttpStatusCode.NotFound) return false;
                response.EnsureSuccessStatusCode();
                return true;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                if (attempt == attempts)
                    throw AppException.Unavailable("DOFUS_ASSET_UNAVAILABLE", $"Impossible de vérifier {path} : {exception.Message}");
                await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt));
            }
        }
    }
}
