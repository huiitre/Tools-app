using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Savings.Domain;

// Taux annuel en pourcentage (1,7 = 1,7 %), valable de EffectiveFrom jusqu'au taux suivant.
public sealed record SavingsRate(DateOnly EffectiveFrom, decimal Rate)
{
    public static SavingsRate Create(DateOnly? effectiveFrom, decimal? rate)
    {
        if (effectiveFrom is null)
            throw AppException.Validation("BOURSE_RATE_DATE_REQUIRED", "La date d'effet est obligatoire.");
        if (rate is null || rate < 0 || rate > 100)
            throw AppException.Validation("BOURSE_RATE_INVALID", "Le taux doit être compris entre 0 et 100 %.");

        return new SavingsRate(effectiveFrom.Value, rate.Value);
    }
}

public sealed record SavingsProduct(string Code, string Name, IReadOnlyList<SavingsRate> Rates)
{
    // Avant le premier taux connu, le premier taux s'applique : l'historique commence en 2020.
    public decimal RateOn(DateOnly date)
    {
        var applicable = Rates.Where(r => r.EffectiveFrom <= date).MaxBy(r => r.EffectiveFrom);
        return (applicable ?? Rates.MinBy(r => r.EffectiveFrom))?.Rate ?? 0m;
    }

    public decimal CurrentRate(DateOnly today) => RateOn(today);
}
