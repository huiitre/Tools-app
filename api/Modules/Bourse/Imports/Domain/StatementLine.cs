using System.Globalization;
using Tools.Api.Modules.Bourse.Accounts.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Domain;

// Ligne d'un relevé de courtier, normalisée quel que soit le format d'origine.
public sealed record StatementLine(
    string Label,
    OperationType Type,
    DateOnly Date,
    OperationAmounts Amounts);

public static class StatementLines
{
    // Texte canonique d'une ligne, rang compris. Le rang distingue deux lignes identiques du même
    // relevé (exécutions partielles d'un même ordre) : deux relevés qui se chevauchent donnent les
    // mêmes rangs aux mêmes lignes, un réimport ne crée donc pas de doublon.
    public static IReadOnlyList<string> CanonicalTexts(long accountId, IReadOnlyList<StatementLine> lines)
    {
        var seen = new Dictionary<string, int>();
        var texts = new List<string>(lines.Count);

        foreach (var line in lines)
        {
            var content = Content(accountId, line);
            var rank = seen.GetValueOrDefault(content);
            seen[content] = rank + 1;
            texts.Add($"{content}|{rank}");
        }

        return texts;
    }

    private static string Content(long accountId, StatementLine line)
    {
        var a = line.Amounts;
        return string.Join('|',
            accountId.ToString(CultureInfo.InvariantCulture),
            line.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            line.Label,
            line.Type.ToCode(),
            Format(a.Quantity), Format(a.Price), Format(a.GrossAmount), Format(a.Fees), Format(a.NetAmount));
    }

    // Sans zéros de fin : 372.0 et 372 désignent la même quantité.
    private static string Format(decimal value) => value.ToString("0.############", CultureInfo.InvariantCulture);
}
