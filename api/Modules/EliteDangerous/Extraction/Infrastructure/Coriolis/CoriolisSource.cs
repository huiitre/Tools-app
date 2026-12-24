using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.Coriolis;

// Caractéristiques des vaisseaux, des modules et des plans, maintenues par EDCD (github.com/EDCD/coriolis-data).
// Branche develop : les nouveaux vaisseaux y arrivent des mois avant master.
public sealed class CoriolisSource(HttpClient httpClient) : IEliteDataSource
{
    public const string BaseUrl = "https://codeload.github.com/EDCD/coriolis-data/";

    private const string LastCommitUrl = "https://api.github.com/repos/EDCD/coriolis-data/commits/develop";

    public string Code => "coriolis";

    public async Task<string> ReadVersion()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LastCommitUrl);
        request.Headers.Accept.ParseAdd("application/vnd.github.sha");
        using var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).Trim();
    }

    // Une seule archive plutôt que la centaine de fichiers du dépôt un par un.
    public async Task<EliteSourceData> Read()
    {
        await using var archive = await httpClient.GetStreamAsync("tar.gz/refs/heads/develop");
        var files = await CoriolisReader.ReadArchive(archive);
        var (entries, warnings) = CoriolisReader.ReadEntries(files);
        return new EliteSourceData([], [], [], [], [], files, warnings) { Outfitting = entries };
    }
}
