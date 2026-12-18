using System.Text.Json;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Bourse.Instruments.Domain;

namespace Tools.Api.Modules.Bourse.Instruments.Infrastructure.Yahoo;

// API publique non officielle de Yahoo Finance, sans clé : elle peut changer ou bloquer sans préavis.
// - recherche par ISIN : /v1/finance/search ;
// - cours quotidiens : /v8/finance/chart, une barre par séance, datée dans le fuseau de la place.
public sealed class YahooFinanceProvider(
    HttpClient httpClient,
    ILogger<YahooFinanceProvider> logger) : IMarketDataProvider
{
    private static readonly string[] SupportedQuoteTypes = ["ETF", "EQUITY", "MUTUALFUND"];

    // Euronext Paris en priorité : la place des comptes PEA français.
    private const string PreferredExchange = "PAR";

    public async Task<MarketInstrument?> FindByIsin(string isin, CancellationToken cancellationToken)
    {
        using var search = await Get($"v1/finance/search?q={Uri.EscapeDataString(isin)}&quotesCount=10&newsCount=0", cancellationToken);

        var quotes = search.RootElement.TryGetProperty("quotes", out var q) ? q.EnumerateArray().ToList() : [];
        var candidates = quotes
            .Where(e => SupportedQuoteTypes.Contains(Text(e, "quoteType")) && Text(e, "symbol") is not null)
            .ToList();
        if (candidates.Count == 0) return null;

        var quote = candidates.FirstOrDefault(e => Text(e, "exchange") == PreferredExchange);
        if (quote.ValueKind == JsonValueKind.Undefined) quote = candidates[0];

        var ticker = Text(quote, "symbol")!;
        var name = Text(quote, "longname") ?? Text(quote, "shortname") ?? ticker;

        using var chart = await Get($"v8/finance/chart/{Uri.EscapeDataString(ticker)}?range=5d&interval=1d", cancellationToken);
        var currency = Text(Meta(chart), "currency") ?? "EUR";

        return new MarketInstrument(ticker, name, currency);
    }

    public async Task<List<DailyPrice>> GetDailyCloses(string ticker, DateOnly from, CancellationToken cancellationToken)
    {
        var period1 = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        var period2 = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds();

        using var chart = await Get(
            $"v8/finance/chart/{Uri.EscapeDataString(ticker)}?period1={period1}&period2={period2}&interval=1d", cancellationToken);

        var result = Result(chart);
        var meta = result.GetProperty("meta");
        var offset = meta.TryGetProperty("gmtoffset", out var o) ? o.GetInt64() : 0;

        var prices = new Dictionary<DateOnly, decimal>();
        if (result.TryGetProperty("timestamp", out var timestamps))
        {
            var closes = result.GetProperty("indicators").GetProperty("quote")[0].GetProperty("close");
            var index = 0;
            foreach (var timestamp in timestamps.EnumerateArray())
            {
                var close = closes[index++];
                // Une séance sans cours (jour férié partiel, cotation suspendue) est ignorée.
                if (close.ValueKind != JsonValueKind.Number || close.GetDecimal() <= 0) continue;
                prices[LocalDate(timestamp.GetInt64(), offset)] = Math.Round(close.GetDecimal(), 6);
            }
        }

        // Le dernier prix échangé remplace la barre du jour : il est plus frais pendant la séance.
        if (meta.TryGetProperty("regularMarketTime", out var time) && meta.TryGetProperty("regularMarketPrice", out var price)
            && price.ValueKind == JsonValueKind.Number && price.GetDecimal() > 0)
        {
            var date = LocalDate(time.GetInt64(), offset);
            if (date >= from) prices[date] = Math.Round(price.GetDecimal(), 6);
        }

        return prices.Where(p => p.Key >= from).OrderBy(p => p.Key).Select(p => new DailyPrice(p.Key, p.Value)).ToList();
    }

    private static DateOnly LocalDate(long unixSeconds, long offsetSeconds) =>
        DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(unixSeconds + offsetSeconds).UtcDateTime);

    private static JsonElement Result(JsonDocument chart)
    {
        var root = chart.RootElement.GetProperty("chart");
        var results = root.GetProperty("result");
        if (results.ValueKind != JsonValueKind.Array || results.GetArrayLength() == 0)
            throw BourseErrors.MarketDataUnavailable();
        return results[0];
    }

    private static JsonElement Meta(JsonDocument chart) => Result(chart).GetProperty("meta");

    private static string? Text(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // Injoignable, délai dépassé, réponse non 2xx ou illisible : la source est indisponible.
    private async Task<JsonDocument> Get(string path, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(path, cancellationToken);
            var payload = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Yahoo Finance a répondu {Status} sur {Path}.", (int)response.StatusCode, path);
                throw BourseErrors.MarketDataUnavailable();
            }

            return JsonDocument.Parse(payload);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException
                                      && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(error, "Yahoo Finance injoignable ou réponse illisible sur {Path}.", path);
            throw BourseErrors.MarketDataUnavailable();
        }
    }
}
