namespace Tools.Api.Modules.Core.Mail.Application;

public enum ReportStatus
{
    Success,
    Info,
    Warning,
    Error
}

// Mail de rapport technique (extracteurs, tâches planifiées) : mis en page par IReportMailRenderer, toujours le même gabarit.
public sealed record ReportMail(
    string Subject,
    ReportStatus Status,
    string Title,
    IReadOnlyList<ReportField> Fields,
    IReadOnlyList<ReportSection> Sections);

public sealed record ReportField(string Label, string Value);

// Preformatted : bloc à chasse fixe, pour une trace d'erreur ou un rapport déjà aligné.
public sealed record ReportSection(string Title, IReadOnlyList<string> Lines, bool Preformatted = false);
