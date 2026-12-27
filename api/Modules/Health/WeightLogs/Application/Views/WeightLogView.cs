using Tools.Api.Modules.Health.WeightLogs.Domain;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Views;

public sealed record WeightLogView(
    long Id,
    decimal Weight,
    DateTimeOffset LogDate,
    string? Notes,
    decimal? WaistCm)
{
    public static WeightLogView From(WeightLog weightLog) => new(
        weightLog.Id!.Value,
        weightLog.Weight,
        weightLog.LogDate,
        weightLog.Notes,
        weightLog.WaistCm);
}
