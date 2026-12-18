namespace Tools.Api.Modules.Bourse.Instruments.Infrastructure.Yahoo;

public sealed class YahooFinanceOptions
{
    public const string SectionName = "Bourse:YahooFinance";

    public string BaseUrl { get; set; } = "https://query1.finance.yahoo.com";
    public int TimeoutSeconds { get; set; } = 20;

    // Yahoo refuse les requêtes sans User-Agent de navigateur.
    public string UserAgent { get; set; } = "Mozilla/5.0";
}
