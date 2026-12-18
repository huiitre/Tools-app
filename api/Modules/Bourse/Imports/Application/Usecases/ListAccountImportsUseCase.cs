using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;
using Tools.Api.Modules.Bourse.Imports.Application.Views;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Application.Usecases;

// Historique des imports du compte, les plus récents d'abord.
public sealed class ListAccountImportsUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    IImportRepository importRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<ImportView>> Execute(long accountId)
    {
        _ = await accountRepository.FindByIdAndUserId(accountId, CurrentUser.UserId)
            ?? throw BourseErrors.AccountNotFound();

        return (await importRepository.FindAllByAccountId(accountId)).Select(ImportView.From).ToList();
    }
}
