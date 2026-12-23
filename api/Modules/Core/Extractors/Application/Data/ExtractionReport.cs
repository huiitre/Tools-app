using System.Text.Json.Serialization;
using Tools.Api.Modules.Core.Extractors.Domain;

namespace Tools.Api.Modules.Core.Extractors.Application.Data;

// En texte dans la réponse de la route (« Updated »), pas en nombre.
[JsonConverter(typeof(JsonStringEnumConverter<ExtractionOutcome>))]
public enum ExtractionOutcome
{
    // Aucune source n'a changé : rien n'a été téléchargé.
    Unchanged,
    // Une source a changé, mais les fichiers produits sont identiques.
    OutputUnchanged,
    Updated
}

public sealed record ExtractionReport(
    string Extractor,
    ExtractionOutcome Outcome,
    IReadOnlyList<string> ChangedSources,
    IReadOnlyList<OutputFile> Files,
    IReadOnlyList<string> Warnings);
