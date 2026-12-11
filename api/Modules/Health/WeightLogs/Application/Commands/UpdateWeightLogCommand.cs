namespace Tools.Api.Modules.Health.WeightLogs.Application.Commands;

// Champ null = inchangé.
public sealed record UpdateWeightLogCommand(
    long WeightLogId,
    decimal? Weight,
    DateTimeOffset? LogDate,
    string? Notes);
