using Tools.Api.Modules.Bourse.Common.Domain;

namespace Tools.Api.Modules.Bourse.Savings.Domain;

// Solde d'un livret réglementé alimenté par les mêmes versements, règle des quinzaines :
// - un versement rapporte à partir du 1er ou du 16 qui suit ;
// - un retrait cesse de rapporter dès le début de sa quinzaine ;
// - les intérêts sont capitalisés au 31 décembre.
// shortcut: plafond du livret ignoré (Livret A 22 950 €, LDDS 12 000 €), à ajouter si la comparaison doit le refléter.
public static class SavingsSimulator
{
    private const int QuinzainesPerYear = 24;

    // `deposits` : montants positifs versés, négatifs retirés. Valeur au jour `at`, intérêts courus compris.
    public static decimal ValueAt(SavingsProduct product, IReadOnlyList<Cashflow> deposits, DateOnly at)
    {
        var flows = deposits.Where(d => d.Date <= at).ToList();
        if (flows.Count == 0) return 0m;

        var bearingDelta = new Dictionary<int, decimal>();
        foreach (var flow in flows)
        {
            var quinzaine = flow.Amount >= 0 ? QuinzaineOf(flow.Date) + 1 : QuinzaineOf(flow.Date);
            bearingDelta[quinzaine] = bearingDelta.GetValueOrDefault(quinzaine) + flow.Amount;
        }

        var bearing = 0m;
        var capitalized = 0m;
        var accrued = 0m;
        var last = QuinzaineOf(at);

        for (var q = bearingDelta.Keys.Min(); q < last; q++)
        {
            bearing += bearingDelta.GetValueOrDefault(q);
            if (bearing > 0) accrued += bearing * product.RateOn(StartOf(q)) / 100m / QuinzainesPerYear;

            if (q % QuinzainesPerYear == QuinzainesPerYear - 1)
            {
                bearing += accrued;
                capitalized += accrued;
                accrued = 0m;
            }
        }

        return Math.Round(flows.Sum(f => f.Amount) + capitalized + accrued, 2);
    }

    // Projection simple au taux actuel, intérêts capitalisés chaque année.
    public static decimal Project(decimal amount, decimal annualRatePercent, int years) =>
        Math.Round(amount * (decimal)Math.Pow(1 + (double)annualRatePercent / 100, years), 2);

    // Somme de départ puis un versement au début de chaque mois, intérêts capitalisés chaque mois au taux actuel.
    public static decimal ProjectMonthly(decimal initial, decimal monthly, decimal annualRatePercent, int months)
    {
        var factor = Math.Pow(1 + (double)annualRatePercent / 100, 1.0 / 12);
        var value = (double)initial;
        for (var m = 0; m < months; m++) value = (value + (double)monthly) * factor;
        return Math.Round((decimal)value, 2);
    }

    private static int QuinzaineOf(DateOnly date) =>
        (date.Year * 12 + date.Month - 1) * 2 + (date.Day >= 16 ? 1 : 0);

    private static DateOnly StartOf(int quinzaine)
    {
        var month = quinzaine / 2;
        return new DateOnly(month / 12, month % 12 + 1, quinzaine % 2 == 0 ? 1 : 16);
    }
}
