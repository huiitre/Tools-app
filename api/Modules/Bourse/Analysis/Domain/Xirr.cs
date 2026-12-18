using Tools.Api.Modules.Bourse.Common.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Domain;

// Taux de rendement annualisé (TRI) d'une suite de flux datés, convention Excel XIRR (base 365).
public static class Xirr
{
    private const double Tolerance = 1e-9;

    // Null quand il n'existe pas : flux tous du même signe, ou aucune solution entre -99,99 % et +1 000 000 %.
    public static double? Compute(IReadOnlyList<Cashflow> cashflows)
    {
        if (cashflows.Count < 2
            || !cashflows.Any(c => c.Amount < 0)
            || !cashflows.Any(c => c.Amount > 0))
        {
            return null;
        }

        var start = cashflows.Min(c => c.Date);
        var flows = cashflows
            .Select(c => (Years: (c.Date.DayNumber - start.DayNumber) / 365.0, Amount: (double)c.Amount))
            .ToList();

        double Npv(double rate) => flows.Sum(f => f.Amount / Math.Pow(1 + rate, f.Years));

        // Dichotomie : plus lente que Newton, mais elle converge toujours quand la solution est encadrée.
        var low = -0.9999;
        var high = 10000.0;
        var npvLow = Npv(low);
        if (npvLow * Npv(high) > 0) return null;

        for (var i = 0; i < 300; i++)
        {
            var mid = (low + high) / 2;
            var npvMid = Npv(mid);
            if (Math.Abs(npvMid) < Tolerance || high - low < Tolerance) return mid;

            if (npvLow * npvMid < 0)
            {
                high = mid;
            }
            else
            {
                low = mid;
                npvLow = npvMid;
            }
        }

        return (low + high) / 2;
    }
}
