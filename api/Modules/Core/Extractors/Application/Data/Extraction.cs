namespace Tools.Api.Modules.Core.Extractors.Application.Data;

// Résultat d'un extracteur : ses fichiers, la copie brute de chaque source lue, et les points à relire.
public sealed record Extraction(
    IReadOnlyList<ExtractedFile> Files,
    IReadOnlyList<SourceFiles> Sources,
    IReadOnlyList<string> Warnings);

// Fichiers d'une source tels que téléchargés, gardés pour relire ce qu'on a reçu.
public sealed record SourceFiles(string Code, IReadOnlyList<ExtractedFile> Files);

// Name est relatif au dossier de l'extracteur, par exemple engineering/items.json.
public sealed record ExtractedFile(string Name, byte[] Content);
