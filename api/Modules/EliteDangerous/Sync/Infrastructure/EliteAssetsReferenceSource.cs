using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Sync.Infrastructure;

// Lit les fichiers de l'extracteur sur le CDN des assets, comme Temtem : la QA, sans le volume, lit les mêmes.
public sealed class EliteAssetsReferenceSource(HttpClient httpClient) : IEliteReferenceSource
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<List<EliteItem>> FetchItems() => Read<EliteItem>("items.json");

    public Task<List<EliteModule>> FetchModules() => Read<EliteModule>("modules.json");

    public Task<List<EliteRecipe>> FetchRecipes() => Read<EliteRecipe>("recipes.json");

    public Task<List<EliteEngineer>> FetchEngineers() => Read<EliteEngineer>("engineers.json");

    public Task<List<EliteOutfittingEntry>> FetchOutfitting() => Read<EliteOutfittingEntry>("outfitting.json", optional: true);

    private async Task<List<T>> Read<T>(string fileName, bool optional = false)
    {
        try
        {
            return await httpClient.GetFromJsonAsync<List<T>>(fileName, Json) ?? [];
        }
        catch (HttpRequestException exception) when (optional && exception.StatusCode == HttpStatusCode.NotFound)
        {
            return [];
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw AppException.Unavailable(
                "ELITE_REFERENCE_FILE_UNAVAILABLE",
                $"Le fichier {fileName} est indisponible : {exception.Message}");
        }
        catch (JsonException exception)
        {
            throw AppException.Unavailable(
                "ELITE_REFERENCE_FILE_INVALID",
                $"Le fichier {fileName} est illisible : {exception.Message}");
        }
    }
}
