using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Views;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Imports.Application.Services;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Usecases;

public sealed record CreateAccountCommand(string? Broker, string? Kind, string? Label, DateOnly? OpenedOn);

public sealed class CreateAccountUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    BrokerStatementReaders statementReaders,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<AccountView> Execute(CreateAccountCommand command)
    {
        var account = Account.Create(command.Broker, command.Kind, command.Label, command.OpenedOn, BourseCalendar.Today());

        // Un compte sans lecteur de relevé ne pourrait jamais recevoir d'opérations.
        if (!statementReaders.Supports(account.Broker))
            throw BourseErrors.BrokerUnsupported(account.Broker);

        await using var transaction = await transactionManager.BeginAsync();
        var id = await accountRepository.Create(CurrentUser.UserId, account);
        await transaction.CommitAsync();

        return AccountView.From(Account.Rehydrate(id, account.Broker, account.Kind, account.Label, account.OpenedOn));
    }
}
