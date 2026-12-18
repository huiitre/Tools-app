namespace Tools.Api.Modules.Bourse.Analysis.Domain;

public sealed record TaxEstimate(
    DateOnly FiveYearsOn,
    bool FiveYearsReached,
    decimal TaxNow,
    decimal NetIfSoldNow,
    decimal TaxAfterFiveYears,
    decimal NetIfSoldAfterFiveYears);

// Fiscalité d'un retrait total du PEA, sur le gain seulement (règles 2026, LFSS 2026).
// - avant 5 ans : PFU 31,4 % (12,8 % d'impôt + 18,6 % de prélèvements sociaux) ;
// - après 5 ans : 18,6 % de prélèvements sociaux, exonéré d'impôt sur le revenu.
public static class PeaTaxation
{
    public const decimal RateBeforeFiveYears = 0.314m;
    public const decimal RateAfterFiveYears = 0.186m;

    public static TaxEstimate Estimate(DateOnly openedOn, decimal value, decimal gain, DateOnly today)
    {
        var fiveYearsOn = openedOn.AddYears(5);
        var reached = today >= fiveYearsOn;
        var taxable = Math.Max(gain, 0m);

        var taxAfter = Math.Round(taxable * RateAfterFiveYears, 2);
        var taxNow = reached ? taxAfter : Math.Round(taxable * RateBeforeFiveYears, 2);

        return new TaxEstimate(fiveYearsOn, reached, taxNow, value - taxNow, taxAfter, value - taxAfter);
    }
}
