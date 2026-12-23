using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Domain;

namespace Tools.Api.Modules.Core.Extractors.Application.Ports;

public interface IExtractorOutputStore
{
    Task<ExtractorManifest?> ReadManifest(string assetsFolder);

    // Remplace la copie brute d'une source ; l'ancienne est sauvegardée le temps de l'écriture, puis supprimée.
    Task ReplaceSource(string assetsFolder, SourceFiles source);

    // Le manifeste s'écrit après les fichiers : il n'annonce jamais un fichier absent.
    Task Write(string assetsFolder, IReadOnlyList<ExtractedFile> files, ExtractorManifest manifest);
}
