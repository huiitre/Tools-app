namespace Tools.Api.Modules.Core.Extractors.Domain;

// Ce qu'a vu la dernière extraction : la version de chaque source et l'empreinte de chaque fichier produit.
public sealed record ExtractorManifest(
    string Extractor,
    DateTime ExtractedAt,
    IReadOnlyList<SourceVersion> Sources,
    IReadOnlyList<OutputFile> Outputs)
{
    // Une source absente du manifeste compte comme changée : elle vient d'être ajoutée à l'extracteur.
    public IReadOnlyList<string> ChangedSources(IReadOnlyList<SourceVersion> current) =>
        [.. current
            .Where(source => !Sources.Any(known => known.Code == source.Code && known.Version == source.Version))
            .Select(source => source.Code)];

    public bool HasSameOutputs(IReadOnlyList<OutputFile> outputs) =>
        outputs.Count == Outputs.Count
        && outputs.All(output => Outputs.Any(known => known.File == output.File && known.Sha256 == output.Sha256));
}

public sealed record SourceVersion(string Code, string Version);

public sealed record OutputFile(string File, string Sha256);
