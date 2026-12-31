namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

// Interrupted : l'API s'est arrêtée pendant l'import.
public enum SpanshImportStatus
{
    Running,
    Completed,
    Cancelled,
    Interrupted,
    Failed,
}
