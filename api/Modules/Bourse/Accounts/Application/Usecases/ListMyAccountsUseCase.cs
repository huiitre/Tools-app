using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Views;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Usecases;

public sealed class ListMyAccountsUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<AccountView>> Execute()
    {
        var accounts = await accountRepository.FindAllByUserId(CurrentUser.UserId);
        return accounts.Select(AccountView.From).ToList();
    }
}
