using System.Globalization;
using System.IO.Compression;
using System.Text;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Bourse.Imports.Domain;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Imports.Infrastructure.Fortuneo;

// « Historique des opérations » titres de Fortuneo : zip contenant un CSV, ou le CSV seul.
// ISO-8859-1, séparateur `;` (aussi en fin de ligne), décimales au point, dates JJ/MM/AAAA,
// montants d'achat négatifs. Aucun ISIN ni identifiant d'opération.
public sealed class FortuneoStatementReader : IBrokerStatementReader
{
    private static readonly string[] ExpectedHeader =
        ["libellé", "Opération", "Place", "Date", "Qté", "Prix d'éxé", "Montant brut", "Courtage/Prélèvement", "Montant net", "Devise"];

    // Seuls les libellés vus dans un relevé réel sont reconnus : un autre fait échouer l'import
    // plutôt que d'être deviné.
    private static readonly Dictionary<string, OperationType> OperationLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Achat Comptant"] = OperationType.Buy
    };

    public string Broker => "FORTUNEO";
    public string DisplayName => "Fortuneo";

    public IReadOnlyList<StatementLine> Read(byte[] content)
    {
        var lines = Encoding.Latin1.GetString(Unzip(content))
            .Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.Length > 0)
            .ToList();

        if (lines.Count == 0 || !Cells(lines[0]).Take(ExpectedHeader.Length).SequenceEqual(ExpectedHeader))
            throw Invalid("Ce fichier n'est pas un historique des opérations titres Fortuneo.");

        return lines.Skip(1).Select((line, index) => ReadLine(Cells(line), index + 2)).ToList();
    }

    private static StatementLine ReadLine(string[] cells, int lineNumber)
    {
        if (cells.Length < ExpectedHeader.Length)
            throw Invalid($"Ligne {lineNumber} : {cells.Length} colonnes au lieu de {ExpectedHeader.Length}.");

        var label = cells[0].Trim();
        if (label.Length == 0) throw Invalid($"Ligne {lineNumber} : libellé vide.");

        if (!OperationLabels.TryGetValue(cells[1].Trim(), out var type))
            throw Invalid($"Ligne {lineNumber} : opération « {cells[1].Trim()} » non prise en charge.");

        if (!DateOnly.TryParseExact(cells[3].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw Invalid($"Ligne {lineNumber} : date « {cells[3].Trim()} » illisible.");

        var currency = cells[9].Trim();
        if (currency != "EUR") throw Invalid($"Ligne {lineNumber} : devise {currency} non prise en charge (EUR seulement).");

        var quantity = Number(cells[4], lineNumber);
        var price = Number(cells[5], lineNumber);
        if (quantity == 0 || price <= 0) throw Invalid($"Ligne {lineNumber} : quantité ou prix nul.");

        // Le signe ne sert qu'au sens de l'opération, déjà connu par son libellé.
        var amounts = new OperationAmounts(
            Math.Abs(quantity),
            price,
            Math.Abs(Number(cells[6], lineNumber)),
            Math.Abs(Number(cells[7], lineNumber)),
            Math.Abs(Number(cells[8], lineNumber)));

        return new StatementLine(label, type, date, amounts);
    }

    private static byte[] Unzip(byte[] content)
    {
        // Signature « PK » : archive zip. Le premier .csv qu'elle contient est lu.
        if (content.Length < 2 || content[0] != 'P' || content[1] != 'K') return content;

        try
        {
            using var archive = new ZipArchive(new MemoryStream(content), ZipArchiveMode.Read);
            var entry = archive.Entries.FirstOrDefault(e => e.FullName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                ?? throw Invalid("L'archive ne contient aucun fichier CSV.");
            if (entry.Length > 5 * 1024 * 1024) throw Invalid("Le CSV de l'archive dépasse 5 Mo.");

            using var stream = entry.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return buffer.ToArray();
        }
        catch (InvalidDataException)
        {
            throw Invalid("Archive zip illisible.");
        }
    }

    private static string[] Cells(string line) => line.Split(';');

    private static decimal Number(string cell, int lineNumber) =>
        decimal.TryParse(cell.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw Invalid($"Ligne {lineNumber} : nombre « {cell.Trim()} » illisible.");

    private static AppException Invalid(string message) => AppException.Validation("BOURSE_STATEMENT_INVALID", message);
}
