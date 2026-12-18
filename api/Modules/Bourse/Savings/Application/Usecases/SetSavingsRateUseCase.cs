using Tools.Api.Modules.Bourse.Savings.Application.Ports;
using Tools.Api.Modules.Bourse.Savings.Domain;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Bourse.Savings.Application.Usecases;

public sealed record SetSavingsRateCommand(string ProductCode, DateOnly? EffectiveFrom, decimal? Rate);

// Taux communs à tous les utilisateurs : réservé aux administrateurs du module.
public sealed class SetSavingsRateUseCase(
    UseCaseAuthorizer authorizer,
    ISavingsRepository savingsRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Admin;
    protected override ModuleCode? RequiredModule => ModuleCode.Bourse;

    public async Task Execute(SetSavingsRateCommand command)
    {
        var rate = SavingsRate.Create(command.EffectiveFrom, command.Rate);
        var code = command.ProductCode.Trim().ToUpperInvariant();

        if (!await savingsRepository.ProductExists(code))
            throw AppException.NotFound("BOURSE_SAVINGS_PRODUCT_NOT_FOUND", $"Livret inconnu : {code}.");

        await using var transaction = await transactionManager.BeginAsync();
        await savingsRepository.UpsertRate(code, rate);
        await transaction.CommitAsync();
    }
}
