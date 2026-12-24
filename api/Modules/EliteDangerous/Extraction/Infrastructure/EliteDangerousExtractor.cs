using System.Text.Json;
using System.Text.Json.Serialization;
// Le dossier Extraction de ce module porte le même nom que le type commun.
using ExtractionResult = Tools.Api.Modules.Core.Extractors.Application.Data.Extraction;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Application.Ports;
using Tools.Api.Modules.Core.Extractors.Domain;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Extraction.Application;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure;

// Données de référence Elite : lit toutes les sources, les fusionne et publie items, modules, recettes, ingénieurs et équipement.
// L'ordre des sources est celui de leur enregistrement dans EliteDangerousModule, du plus prioritaire au moins.
public sealed class EliteDangerousExtractor(IEnumerable<IEliteDataSource> sources) : IGameExtractor
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public ExtractorCode Code => ExtractorCode.EliteDangerous;

    public ModuleCode Module => ModuleCode.EliteDangerous;

    public string AssetsFolder => "tools_elite_dangerous";

    public async Task<IReadOnlyList<SourceVersion>> ReadSourceVersions()
    {
        var versions = new List<SourceVersion>();
        foreach (var source in sources)
        {
            versions.Add(new SourceVersion(source.Code, await source.ReadVersion()));
        }
        return versions;
    }

    // shortcut: toutes les sources sont relues à chaque extraction (quelques Mo) ; ne relire que changedSources le jour où une source devient lourde.
    public async Task<ExtractionResult> Extract(IReadOnlyList<string> changedSources)
    {
        var read = new List<(string Code, EliteSourceData Data)>();
        foreach (var source in sources)
        {
            read.Add((source.Code, await source.Read()));
        }

        var (catalogue, warnings) = EliteDataMerger.Merge(read);

        return new ExtractionResult(
            [
                new ExtractedFile("items.json", JsonSerializer.SerializeToUtf8Bytes(catalogue.Items, Json)),
                new ExtractedFile("modules.json", JsonSerializer.SerializeToUtf8Bytes(catalogue.Modules, Json)),
                new ExtractedFile("recipes.json", JsonSerializer.SerializeToUtf8Bytes(catalogue.Recipes, Json)),
                new ExtractedFile("engineers.json", JsonSerializer.SerializeToUtf8Bytes(catalogue.Engineers, Json)),
                new ExtractedFile("outfitting.json", JsonSerializer.SerializeToUtf8Bytes(catalogue.Outfitting, Json))
            ],
            [.. read.Select(entry => new SourceFiles(entry.Code, entry.Data.RawFiles))],
            warnings);
    }
}
