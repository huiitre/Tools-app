using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Usecases;

// Supprime le compte avec ses imports et ses opérations.
public sealed class DeleteAccountUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task Execute(long accountId)
    {
        await using var transaction = await transactionManager.BeginAsync();
        if (!await accountRepository.Delete(accountId, CurrentUser.UserId))
            throw BourseErrors.AccountNotFound();
        await transaction.CommitAsync();
    }
}
