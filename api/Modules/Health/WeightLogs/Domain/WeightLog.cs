using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Health.WeightLogs.Domain;

public sealed class WeightLog
{
    public long? Id { get; }

    public decimal Weight
    {
        get;
        private set
        {
            if (value <= 0) throw AppException.Validation("WEIGHT_MUST_BE_POSITIVE", "Le poids doit être positif");
            field = value;
        }
    }

    public DateTimeOffset LogDate { get; private set; }

    public string? Notes { get; private set; }

    private WeightLog(long? id, decimal weight, DateTimeOffset logDate, string? notes)
    {
        Id = id;
        Weight = weight;
        LogDate = logDate;
        Notes = notes;
    }

    public static WeightLog Rehydrate(long id, decimal weight, DateTimeOffset logDate, string? notes)
    {
        return new WeightLog(id, weight, logDate, notes);
    }

    // Sans date, la pesée est datée de maintenant.
    public static WeightLog Create(decimal? weight, DateTimeOffset? logDate, string? notes)
    {
        if (weight is null) throw AppException.Validation("WEIGHT_REQUIRED", "Le poids est obligatoire");

        return new WeightLog(null, weight.Value, logDate ?? DateTimeOffset.UtcNow, notes);
    }

    // Un champ null est laissé tel quel : une note ne peut donc pas être effacée.
    public void Update(decimal? weight, DateTimeOffset? logDate, string? notes)
    {
        if (weight.HasValue) Weight = weight.Value;
        if (logDate.HasValue) LogDate = logDate.Value;
        if (notes is not null) Notes = notes;
    }
}
