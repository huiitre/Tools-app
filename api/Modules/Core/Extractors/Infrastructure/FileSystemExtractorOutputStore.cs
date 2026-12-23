using System.Text.Json;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Extractors.Application;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Application.Ports;
using Tools.Api.Modules.Core.Extractors.Domain;

namespace Tools.Api.Modules.Core.Extractors.Infrastructure;

// Écrit sous StorageRoot/<dossier de l'extracteur>, servi ensuite par le CDN des assets.
public sealed class FileSystemExtractorOutputStore(IOptions<ExtractorsOptions> options) : IExtractorOutputStore
{
    private const string ManifestFile = "manifest.json";
    private const string SourcesFolder = "sources";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<ExtractorManifest?> ReadManifest(string assetsFolder)
    {
        var path = Resolve(assetsFolder, ManifestFile);
        if (!File.Exists(path))
        {
            return null;
        }
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<ExtractorManifest>(stream, Json);
    }

    public async Task Write(string assetsFolder, IReadOnlyList<ExtractedFile> files, ExtractorManifest manifest)
    {
        foreach (var file in files)
        {
            await WriteReplacing(Resolve(assetsFolder, file.Name), file.Content);
        }
        await WriteReplacing(Resolve(assetsFolder, ManifestFile), JsonSerializer.SerializeToUtf8Bytes(manifest, Json));
    }

    // sources/<code> devient sources/<code>.backup, la nouvelle copie est écrite dans un dossier vide, puis la
    // sauvegarde est supprimée ; une écriture ratée remet la sauvegarde en place.
    public async Task ReplaceSource(string assetsFolder, SourceFiles source)
    {
        var folder = Resolve(assetsFolder, Path.Combine(SourcesFolder, source.Code));
        var backup = folder + ".backup";

        if (Directory.Exists(backup))
        {
            Directory.Delete(backup, recursive: true);
        }
        if (Directory.Exists(folder))
        {
            Directory.Move(folder, backup);
        }

        try
        {
            Directory.CreateDirectory(folder);
            foreach (var file in source.Files)
            {
                var path = Resolve(assetsFolder, Path.Combine(SourcesFolder, source.Code, file.Name));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await File.WriteAllBytesAsync(path, file.Content);
            }
        }
        catch
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
            if (Directory.Exists(backup))
            {
                Directory.Move(backup, folder);
            }
            throw;
        }

        if (Directory.Exists(backup))
        {
            Directory.Delete(backup, recursive: true);
        }
    }

    // Fichier temporaire puis renommage : le CDN ne sert jamais un fichier à moitié écrit.
    private static async Task WriteReplacing(string path, byte[] content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        await File.WriteAllBytesAsync(temporary, content);
        File.Move(temporary, path, overwrite: true);
    }

    // Un nom de fichier venu d'un extracteur ne sort jamais de son dossier.
    private string Resolve(string assetsFolder, string relativePath)
    {
        var folder = Path.GetFullPath(Path.Combine(options.Value.StorageRoot, assetsFolder));
        var path = Path.GetFullPath(Path.Combine(folder, relativePath));
        if (!path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Chemin hors du dossier de l'extracteur : {relativePath}");
        }
        return path;
    }
}
