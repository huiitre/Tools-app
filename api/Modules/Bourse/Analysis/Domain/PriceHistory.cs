using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Analysis.Domain;

// Cours de clôture d'un instrument, triés par date.
public sealed class PriceHistory
{
    private readonly List<DailyPrice> prices;

    public PriceHistory(IEnumerable<DailyPrice> prices)
    {
        this.prices = prices.OrderBy(p => p.Date).ToList();
    }

    public IReadOnlyList<DailyPrice> Prices => prices;
    public DailyPrice? First => prices.Count > 0 ? prices[0] : null;
    public DailyPrice? Last => prices.Count > 0 ? prices[^1] : null;

    // Dernier cours connu à cette date : un week-end ou un jour férié reprend la veille ouvrée.
    public decimal? CloseOnOrBefore(DateOnly date)
    {
        int low = 0, high = prices.Count - 1;
        DailyPrice? found = null;

        while (low <= high)
        {
            var mid = (low + high) / 2;
            if (prices[mid].Date <= date)
            {
                found = prices[mid];
                low = mid + 1;
            }
            else
            {
                high = mid - 1;
            }
        }

        return found?.Close;
    }
}
