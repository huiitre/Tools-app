using System.Text.Json;
using System.Text.Json.Serialization;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdDiscovery;

// Données fixes tirées une fois de la copie d'octobre d'EDDiscovery (Apache 2.0), dernière version publique :
// seulement ce qui manque aux autres sources ou doit l'emporter sur elles. Remplaçable par une source dynamique.
public sealed class EddiscoveryFixedSource : IEliteDataSource
{
    public const string ResourceName = "eddiscovery-2026-10.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string Code => "eddiscovery-fixed";

    public Task<string> ReadVersion() => Task.FromResult(Load().Document.Version);

    public Task<EliteSourceData> Read()
    {
        var (content, document) = Load();
        return Task.FromResult(new EliteSourceData(
            document.Items,
            [],
            document.Recipes,
            document.Engineers,
            document.RecipeCodes,
            [new ExtractedFile(ResourceName, content)],
            []));
    }

    private static (byte[] Content, FixedDataJson Document) Load()
    {
        using var stream = typeof(EddiscoveryFixedSource).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Ressource {ResourceName} absente de l'assembly.");
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var content = memory.ToArray();
        var document = JsonSerializer.Deserialize<FixedDataJson>(content, Json)
            ?? throw new FormatException($"{ResourceName} vide.");
        return (content, document);
    }

    private sealed record FixedDataJson(
        string Version, List<EliteItem> Items, List<EliteRecipe> Recipes, List<EliteEngineer> Engineers,
        List<EliteRecipeCodes> RecipeCodes);
}
