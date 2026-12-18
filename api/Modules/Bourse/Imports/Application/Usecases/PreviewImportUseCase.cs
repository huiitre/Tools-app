using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Bourse.Imports.Application.Views;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Application.Usecases;

// Lit un relevé sans rien enregistrer : lignes nouvelles, doublons, libellés à rattacher.
public sealed class PreviewImportUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    IInstrumentRepository instrumentRepository,
    StatementAnalyzer statementAnalyzer
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<ImportPreviewView> Execute(long accountId, byte[] content)
    {
        var account = await accountRepository.FindByIdAndUserId(accountId, CurrentUser.UserId)
            ?? throw BourseErrors.AccountNotFound();

        var statement = await statementAnalyzer.Analyze(CurrentUser.UserId, account, content);

        var instruments = (await instrumentRepository.FindByIds(statement.Mappings.Values.Distinct().ToList()))
            .ToDictionary(i => i.Id!.Value);

        var labels = statement.Lines
            .GroupBy(l => l.Line.Label)
            .Select(group =>
            {
                var instrument = group.First().InstrumentId is { } id ? instruments.GetValueOrDefault(id) : null;
                return new StatementLabelView(group.Key, group.Count(), instrument?.Id, instrument?.Name, instrument?.Isin);
            })
            .ToList();

        var alreadyImported = statement.Lines.Count(l => l.AlreadyImported);

        return new ImportPreviewView(
            statement.PeriodFrom,
            statement.PeriodTo,
            statement.Lines.Count,
            statement.Lines.Count - alreadyImported,
            alreadyImported,
            labels);
    }
}
