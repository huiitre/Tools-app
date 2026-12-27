namespace Tools.Api.Modules.Health.WeightLogs.Application.Commands;

// Le propriétaire n'est jamais dans une commande : c'est l'appelant authentifié.
public sealed record CreateWeightLogCommand(
    decimal? Weight,
    DateTimeOffset? LogDate,
    string? Notes,
    decimal? WaistCm);
