using System.Text;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.FdevIds;

// Catalogue des objets et des modules, maintenu par EDCD (github.com/EDCD/FDevIDs).
public sealed class FdevIdsSource(HttpClient httpClient) : IEliteDataSource
{
    public const string BaseUrl = "https://raw.githubusercontent.com/EDCD/FDevIDs/master/";

    // Dernier commit du dépôt, en texte brut : un seul appel, sans rien télécharger d'autre.
    private const string LastCommitUrl = "https://api.github.com/repos/EDCD/FDevIDs/commits/master";

    private static readonly string[] Files =
        ["material.csv", "commodity.csv", "rare_commodity.csv", "microresources.csv", "outfitting.csv", "engineers.csv", "shipyard.csv"];

    public string Code => "fdevids";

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
        var raw = new Dictionary<string, string>();
        foreach (var file in Files)
        {
            raw[file] = await httpClient.GetStringAsync(file);
        }

        var materials = FdevIdsCsvReader.ReadMaterials(raw["material.csv"]);
        var commodities = FdevIdsCsvReader.ReadCommodities(raw["commodity.csv"]);
        var rares = FdevIdsCsvReader.ReadRareCommodities(raw["rare_commodity.csv"]);
        var microResources = FdevIdsCsvReader.ReadMicroResources(raw["microresources.csv"]);
        var modules = FdevIdsCsvReader.ReadModules(raw["outfitting.csv"]);
        var engineers = FdevIdsCsvReader.ReadEngineers(raw["engineers.csv"]);

        return new EliteSourceData(
            [.. materials, .. commodities, .. rares, .. microResources],
            modules,
            [],
            engineers,
            [],
            [.. raw.Select(entry => new ExtractedFile(entry.Key, Encoding.UTF8.GetBytes(entry.Value)))],
            [])
        {
            Outfitting = FdevIdsCsvReader.ReadShipyard(raw["shipyard.csv"])
        };
    }
}
