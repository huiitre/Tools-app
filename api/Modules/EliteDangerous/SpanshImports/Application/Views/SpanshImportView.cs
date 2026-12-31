using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Views;

// État d'un import. RemainingSeconds : estimation, null tant qu'elle n'est pas possible.
public sealed record SpanshImportView(
    string Status,
    DateTime StartedAt,
    string? StartedBy,
    int MaxAgeDays,
    DateTime? FinishedAt,
    double Progress,
    long ElapsedSeconds,
    long? RemainingSeconds,
    long PowerplaySaved,
    long MarketsSaved,
    long Skipped)
{
    public static SpanshImportView From(SpanshImport import, DateTime utcNow) => new(
        import.Status.ToString().ToUpperInvariant(),
        import.StartedAt,
        import.StartedBy,
        import.MaxAgeDays,
        import.FinishedAt,
        import.Progress,
        (long)import.Elapsed(utcNow).TotalSeconds,
        (long?)import.Remaining(utcNow)?.TotalSeconds,
        import.PowerplaySaved,
        import.MarketsSaved,
        import.Skipped);
}
