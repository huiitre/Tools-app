using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Instruments.Domain;

// Titre coté, partagé entre tous les utilisateurs qui le suivent.
public sealed class Instrument
{
    public long? Id { get; }
    public string Isin { get; }
    public string Ticker { get; }
    public string Name { get; }
    public string Currency { get; }

    private Instrument(long? id, string isin, string ticker, string name, string currency)
    {
        Id = id;
        Isin = isin;
        Ticker = ticker;
        Name = name;
        Currency = currency;
    }

    public static Instrument Create(string isin, string ticker, string name, string currency)
    {
        if (string.IsNullOrWhiteSpace(ticker))
            throw AppException.Validation("BOURSE_TICKER_REQUIRED", "Le symbole de cotation est obligatoire.");

        return new Instrument(null, Domain.Isin.Normalize(isin), ticker.Trim(), name.Trim(), currency.Trim().ToUpperInvariant());
    }

    public static Instrument Rehydrate(long id, string isin, string ticker, string name, string currency) =>
        new(id, isin, ticker, name, currency);
}

public static class Isin
{
    // Deux lettres de pays, neuf caractères alphanumériques, un chiffre de contrôle (Luhn).
    public static string Normalize(string? value)
    {
        var isin = (value ?? "").Trim().ToUpperInvariant();

        if (isin.Length != 12
            || !char.IsAsciiLetterUpper(isin[0]) || !char.IsAsciiLetterUpper(isin[1])
            || !isin.All(char.IsAsciiLetterOrDigit)
            || !char.IsAsciiDigit(isin[11])
            || !HasValidCheckDigit(isin))
        {
            throw AppException.Validation("BOURSE_ISIN_INVALID", "ISIN invalide (12 caractères, ex. FR0011869353).");
        }

        return isin;
    }

    private static bool HasValidCheckDigit(string isin)
    {
        // Chaque lettre devient deux chiffres (A = 10 … Z = 35), puis Luhn sur la suite obtenue.
        var digits = string.Concat(isin.Select(c => char.IsAsciiDigit(c) ? c.ToString() : (c - 'A' + 10).ToString()));

        var sum = 0;
        var doubleIt = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var digit = digits[i] - '0';
            if (doubleIt)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }
            sum += digit;
            doubleIt = !doubleIt;
        }

        return sum % 10 == 0;
    }
}

public sealed record DailyPrice(DateOnly Date, decimal Close);
