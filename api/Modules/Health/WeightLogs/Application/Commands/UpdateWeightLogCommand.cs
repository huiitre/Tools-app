namespace Tools.Api.Modules.Health.WeightLogs.Application.Commands;

// Champ null = inchangé ; ClearWaist efface le tour de taille.
public sealed record UpdateWeightLogCommand(
    long WeightLogId,
    decimal? Weight,
    DateTimeOffset? LogDate,
    string? Notes,
    decimal? WaistCm,
    bool ClearWaist);
