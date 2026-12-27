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

    // Tour de taille en centimètres, facultatif.
    public decimal? WaistCm
    {
        get;
        private set
        {
            if (value <= 0) throw AppException.Validation("WAIST_MUST_BE_POSITIVE", "Le tour de taille doit être positif");
            field = value;
        }
    }

    private WeightLog(long? id, decimal weight, DateTimeOffset logDate, string? notes, decimal? waistCm)
    {
        Id = id;
        Weight = weight;
        LogDate = logDate;
        Notes = notes;
        WaistCm = waistCm;
    }

    public static WeightLog Rehydrate(long id, decimal weight, DateTimeOffset logDate, string? notes, decimal? waistCm)
    {
        return new WeightLog(id, weight, logDate, notes, waistCm);
    }

    // Sans date, la pesée est datée de maintenant.
    public static WeightLog Create(decimal? weight, DateTimeOffset? logDate, string? notes, decimal? waistCm)
    {
        if (weight is null) throw AppException.Validation("WEIGHT_REQUIRED", "Le poids est obligatoire");

        return new WeightLog(null, weight.Value, logDate ?? DateTimeOffset.UtcNow, notes, waistCm);
    }

    // Un champ null est laissé tel quel : une note ne peut donc pas être effacée, un tour de taille l'est par clearWaist.
    public void Update(decimal? weight, DateTimeOffset? logDate, string? notes, decimal? waistCm, bool clearWaist)
    {
        if (weight.HasValue) Weight = weight.Value;
        if (logDate.HasValue) LogDate = logDate.Value;
        if (notes is not null) Notes = notes;
        if (clearWaist) WaistCm = null;
        else if (waistCm.HasValue) WaistCm = waistCm;
    }
}
