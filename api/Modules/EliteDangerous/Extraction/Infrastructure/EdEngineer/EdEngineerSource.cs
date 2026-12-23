using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdEngineer;

// Recettes, ingénieurs par grade, déblocages et lieux de récolte (github.com/msarilar/EDEngineer, licence MIT).
// Dépôt archivé depuis mars 2024 : sa version ne bouge plus, l'appel reste le même que pour les autres dépôts.
public sealed class EdEngineerSource(HttpClient httpClient) : IEliteDataSource
{
    public const string BaseUrl = "https://raw.githubusercontent.com/msarilar/EDEngineer/master/EDEngineer/Resources/Data/";

    private const string LastCommitUrl = "https://api.github.com/repos/msarilar/EDEngineer/commits/master";
    private const string EntryDataFile = "entryData.json";
    private const string BlueprintsFile = "blueprints.json";

    public string Code => "edengineer";

    public async Task<string> ReadVersion()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LastCommitUrl);
        request.Headers.Accept.ParseAdd("application/vnd.github.sha");
        using var response = await httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadAsStringAsync()).Trim();
    }

    public async Task<EliteSourceData> Read()
    {
        var entryData = await httpClient.GetByteArrayAsync(EntryDataFile);
        var blueprints = await httpClient.GetByteArrayAsync(BlueprintsFile);
        var (items, recipes, warnings) = EdEngineerReader.Read(entryData, blueprints);

        return new EliteSourceData(
            items,
            [],
            recipes,
            [],
            [],
            [new ExtractedFile(EntryDataFile, entryData), new ExtractedFile(BlueprintsFile, blueprints)],
            warnings);
    }
}
