using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Domain;

public sealed record ProjectionScenario(int Years, decimal Pessimistic, decimal Median, decimal Optimistic);

// Prévision tirée de l'historique de l'instrument : rendement et volatilité passés, extrapolés selon
// une loi log-normale (mouvement brownien géométrique, modèle standard). Pessimiste et optimiste
// encadrent 80 % des issues (déciles 10 et 90). Ce n'est pas une promesse : le passé peut ne pas se répéter.
public sealed class ProjectionModel
{
    private const double TradingDaysPerYear = 252;
    private const double Decile90 = 1.2815515655446004;

    // Moins de 5 ans d'historique : prévision signalée comme peu fiable.
    public const double ReliableHistoryYears = 5;

    public double AnnualLogReturn { get; }
    public double AnnualVolatility { get; }
    public double HistoryYears { get; }
    public DateOnly HistoryFrom { get; }

    private ProjectionModel(double annualLogReturn, double annualVolatility, double historyYears, DateOnly historyFrom)
    {
        AnnualLogReturn = annualLogReturn;
        AnnualVolatility = annualVolatility;
        HistoryYears = historyYears;
        HistoryFrom = historyFrom;
    }

    // Rendement annuel médian, ex. 0,08 = 8 %/an.
    public double MedianAnnualReturn => Math.Exp(AnnualLogReturn) - 1;
    public bool IsReliable => HistoryYears >= ReliableHistoryYears;

    // Null sous deux mois de cours : trop peu pour estimer quoi que ce soit.
    public static ProjectionModel? FromPrices(IReadOnlyList<DailyPrice> prices)
    {
        var sorted = prices.OrderBy(p => p.Date).ToList();
        if (sorted.Count < 40) return null;

        var returns = new List<double>(sorted.Count - 1);
        for (var i = 1; i < sorted.Count; i++)
            returns.Add(Math.Log((double)sorted[i].Close / (double)sorted[i - 1].Close));

        var mean = returns.Average();
        var variance = returns.Sum(r => (r - mean) * (r - mean)) / (returns.Count - 1);
        var years = (sorted[^1].Date.DayNumber - sorted[0].Date.DayNumber) / 365.25;

        // Rendement mesuré sur la période réelle (premier → dernier cours) plutôt que par jour de cotation :
        // il ne dépend pas du nombre de jours fériés.
        var annualLogReturn = Math.Log((double)sorted[^1].Close / (double)sorted[0].Close) / years;

        return new ProjectionModel(annualLogReturn, Math.Sqrt(variance * TradingDaysPerYear), years, sorted[0].Date);
    }

    public ProjectionScenario Project(decimal amount, int years)
    {
        var drift = AnnualLogReturn * years;
        var spread = Decile90 * AnnualVolatility * Math.Sqrt(years);

        decimal At(double logGrowth) => Math.Round(amount * (decimal)Math.Exp(logGrowth), 2);

        return new ProjectionScenario(years, At(drift - spread), At(drift), At(drift + spread));
    }
}
