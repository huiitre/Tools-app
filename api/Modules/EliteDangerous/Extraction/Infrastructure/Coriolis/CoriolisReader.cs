using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.Coriolis;

// Range chaque objet des fichiers JSON de coriolis-data sous sa nature et sa clé, sans toucher à son contenu.
public static class CoriolisReader
{
    private const string ShipSlotsFile = "ships/ship-slots.json";
    private static readonly string[] Folders = ["ships/", "modules/", "modifications/"];

    private static readonly Dictionary<string, OutfittingKind> ModificationFiles = new()
    {
        ["modifications/blueprints.json"] = OutfittingKind.Blueprint,
        ["modifications/specials.json"] = OutfittingKind.Special,
        ["modifications/modifierActions.json"] = OutfittingKind.ModifierAction,
        ["modifications/modifications.json"] = OutfittingKind.Modification,
        ["modifications/modules.json"] = OutfittingKind.ModuleModifications
    };

    // Fichiers JSON de données de l'archive, sans le dossier racine que GitHub ajoute.
    public static async Task<List<ExtractedFile>> ReadArchive(Stream archive)
    {
        await using var unzipped = new GZipStream(archive, CompressionMode.Decompress);
        await using var reader = new TarReader(unzipped);
        var files = new List<ExtractedFile>();
        while (await reader.GetNextEntryAsync() is { } entry)
        {
            var name = entry.Name[(entry.Name.IndexOf('/') + 1)..];
            if (entry.DataStream is null || !name.EndsWith(".json", StringComparison.Ordinal) || !Folders.Any(name.StartsWith))
            {
                continue;
            }
            using var content = new MemoryStream();
            await entry.DataStream.CopyToAsync(content);
            files.Add(new ExtractedFile(name, content.ToArray()));
        }
        return files;
    }

    public static (List<EliteOutfittingEntry> Entries, List<string> Warnings) ReadEntries(IReadOnlyList<ExtractedFile> files)
    {
        var entries = new Dictionary<(OutfittingKind, string), EliteOutfittingEntry>();
        var warnings = new List<string>();

        void Add(OutfittingKind kind, string key, JsonElement data)
        {
            if (!entries.TryAdd((kind, key), new EliteOutfittingEntry(kind, key, data)))
            {
                warnings.Add($"Donnée d'équipement en double ignorée : {kind} {key}.");
            }
        }

        foreach (var file in files)
        {
            using var document = JsonDocument.Parse(file.Content);
            foreach (var property in document.RootElement.Clone().EnumerateObject())
            {
                if (file.Name.StartsWith("modules/", StringComparison.Ordinal))
                {
                    // « modules/internal/cargo_rack.json », groupe « cr » → « internal/cr/<id> ».
                    var category = file.Name.Split('/')[1];
                    foreach (var module in property.Value.EnumerateArray())
                    {
                        Add(OutfittingKind.Module, $"{category}/{property.Name}/{module.GetProperty("id").GetString()}", module);
                    }
                }
                else if (ModificationFiles.TryGetValue(file.Name, out var kind))
                {
                    Add(kind, property.Name, property.Value);
                }
                else if (file.Name.StartsWith("ships/", StringComparison.Ordinal))
                {
                    Add(file.Name == ShipSlotsFile ? OutfittingKind.ShipSlots : OutfittingKind.Ship, property.Name, property.Value);
                }
            }
        }

        // Une archive réorganisée viderait les données d'équipement : mieux vaut garder les précédentes.
        foreach (var kind in new[] { OutfittingKind.Ship, OutfittingKind.ShipSlots, OutfittingKind.Module, OutfittingKind.Blueprint, OutfittingKind.Modification })
        {
            if (!entries.Keys.Any(key => key.Item1 == kind))
            {
                throw new FormatException($"coriolis-data : aucune donnée {kind} dans l'archive.");
            }
        }
        return ([.. entries.Values], warnings);
    }
}
