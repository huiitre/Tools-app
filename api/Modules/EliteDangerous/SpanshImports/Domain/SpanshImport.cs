namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

// Un import de la galaxie habitée. Progress : part du fichier lue, de 0 à 1. Skipped : relevés trop vieux ou déjà connus.
public sealed record SpanshImport(
    long Id,
    DateTime StartedAt,
    string? StartedBy,
    int MaxAgeDays,
    SpanshImportStatus Status,
    DateTime? FinishedAt,
    double Progress,
    long PowerplaySaved,
    long MarketsSaved,
    long Skipped)
{
    // Trop tôt, l'estimation n'a pas de sens.
    private const double MinProgressToEstimate = 0.01;

    public TimeSpan Elapsed(DateTime utcNow) => (FinishedAt ?? utcNow) - StartedAt;

    // Null : import terminé, ou trop récent pour estimer.
    public TimeSpan? Remaining(DateTime utcNow) =>
        Status == SpanshImportStatus.Running && Progress >= MinProgressToEstimate
            ? Elapsed(utcNow) * ((1 - Progress) / Progress)
            : null;
}
