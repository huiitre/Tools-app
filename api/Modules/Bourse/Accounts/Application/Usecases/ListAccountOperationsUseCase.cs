using Tools.Api.Modules.Bourse.Accounts.Application.Ports;
using Tools.Api.Modules.Bourse.Accounts.Application.Services;
using Tools.Api.Modules.Bourse.Accounts.Application.Views;
using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Instruments.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Accounts.Application.Usecases;

// Opérations du compte, les plus récentes d'abord.
public sealed class ListAccountOperationsUseCase(
    UseCaseAuthorizer authorizer,
    IAccountRepository accountRepository,
    IOperationRepository operationRepository,
    IInstrumentRepository instrumentRepository,
    OperationAmountsCipher amountsCipher
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task<List<OperationView>> Execute(long accountId)
    {
        _ = await accountRepository.FindByIdAndUserId(accountId, CurrentUser.UserId)
            ?? throw BourseErrors.AccountNotFound();

        var operations = (await operationRepository.FindAllByAccountId(accountId)).Select(amountsCipher.Decrypt).ToList();
        var names = (await instrumentRepository.FindByIds(operations.Select(o => o.InstrumentId).Distinct().ToList()))
            .ToDictionary(i => i.Id!.Value, i => i.Name);

        return operations
            .OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
            .Select(o => new OperationView(
                o.Id, o.InstrumentId, names.GetValueOrDefault(o.InstrumentId, "?"), o.Type.ToCode(), o.Date,
                o.Amounts.Quantity, o.Amounts.Price, o.Amounts.GrossAmount, o.Amounts.Fees, o.Amounts.NetAmount))
            .ToList();
    }
}
