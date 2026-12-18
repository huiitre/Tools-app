using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Services;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Bourse.Imports.Domain;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Bourse.Imports.Application.Services;

public sealed record AnalyzedLine(StatementLine Line, string Fingerprint, long? InstrumentId, bool AlreadyImported);

public sealed record AnalyzedStatement(
    IReadOnlyList<AnalyzedLine> Lines,
    IReadOnlyList<string> UnmappedLabels,
    IReadOnlyDictionary<string, long> Mappings,
    DateOnly PeriodFrom,
    DateOnly PeriodTo);

// Lit un relevé pour un compte : correspondance des libellés et repérage des lignes déjà importées.
// Ne modifie rien : sert à l'aperçu comme à l'import.
public sealed class StatementAnalyzer(
    BrokerStatementReaders readers,
    ILabelMappingRepository labelMappingRepository,
    IOperationRepository operationRepository,
    OperationAmountsCipher amountsCipher)
{
    // Garde-fou : un relevé Fortuneo de 2 ans pèse quelques Ko.
    public const int MaxFileSizeInBytes = 5 * 1024 * 1024;

    public async Task<AnalyzedStatement> Analyze(long userId, Account account, byte[] content)
    {
        if (content.Length == 0)
            throw AppException.Validation("BOURSE_STATEMENT_EMPTY", "Le fichier est vide.");
        if (content.Length > MaxFileSizeInBytes)
            throw AppException.Validation("BOURSE_STATEMENT_TOO_LARGE", "Le fichier dépasse 5 Mo.");

        var lines = readers.For(account.Broker).Read(content);
        if (lines.Count == 0)
            throw AppException.Validation("BOURSE_STATEMENT_NO_OPERATION", "Le relevé ne contient aucune opération.");

        var mappings = await labelMappingRepository.FindByUserIdAndBroker(userId, account.Broker);
        var existing = await operationRepository.FindFingerprintsByAccountId(account.Id!.Value);
        var texts = StatementLines.CanonicalTexts(account.Id.Value, lines);

        var analyzed = lines
            .Select((line, index) =>
            {
                var fingerprint = amountsCipher.Fingerprint(texts[index]);
                return new AnalyzedLine(
                    line,
                    fingerprint,
                    mappings.TryGetValue(line.Label, out var instrumentId) ? instrumentId : null,
                    existing.Contains(fingerprint));
            })
            .ToList();

        var unmapped = lines.Select(l => l.Label).Distinct().Where(l => !mappings.ContainsKey(l)).ToList();

        return new AnalyzedStatement(analyzed, unmapped, mappings, lines.Min(l => l.Date), lines.Max(l => l.Date));
    }
}
