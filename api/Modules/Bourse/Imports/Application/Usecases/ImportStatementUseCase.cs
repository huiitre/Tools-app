using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Services;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Bourse.Imports.Application.Views;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Application.Usecases;

// Enregistre les lignes nouvelles d'un relevé. Tous les libellés doivent être rattachés à un
// instrument : sinon rien n'est importé.
public sealed class ImportStatementUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    IImportRepository importRepository,
    IOperationRepository operationRepository,
    StatementAnalyzer statementAnalyzer,
    OperationAmountsCipher amountsCipher,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<ImportView> Execute(long accountId, byte[] content)
    {
        var account = await accountRepository.FindByIdAndUserId(accountId, CurrentUser.UserId)
            ?? throw BourseErrors.AccountNotFound();

        var statement = await statementAnalyzer.Analyze(CurrentUser.UserId, account, content);

        if (statement.UnmappedLabels.Count > 0)
        {
            throw AppException.Validation("BOURSE_LABELS_UNMAPPED",
                $"Titres à rattacher à un ISIN avant l'import : {string.Join(", ", statement.UnmappedLabels)}.");
        }

        var newOperations = statement.Lines
            .Where(l => !l.AlreadyImported)
            .Select(l =>
            {
                var (encryptedAmounts, iv) = amountsCipher.Encrypt(l.Line.Amounts);
                return new NewOperation(l.InstrumentId!.Value, l.Line.Type, l.Line.Date, encryptedAmounts, iv, l.Fingerprint);
            })
            .ToList();

        await using var transaction = await transactionManager.BeginAsync();
        var importId = await importRepository.Create(
            accountId, statement.PeriodFrom, statement.PeriodTo, statement.Lines.Count, newOperations.Count);
        await operationRepository.CreateMany(accountId, importId, newOperations);
        await transaction.CommitAsync();

        return new ImportView(importId, DateTimeOffset.UtcNow, statement.PeriodFrom, statement.PeriodTo,
            statement.Lines.Count, newOperations.Count);
    }
}
