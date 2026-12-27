using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.WeightLogs.Application.Commands;
using Tools.Api.Modules.Health.WeightLogs.Application.Ports;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Usecases;

public sealed class UpdateWeightLogUseCase(
    UseCaseAuthorizer authorizer,
    IWeightLogRepository weightLogRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task Execute(UpdateWeightLogCommand command)
    {
        var weightLog = await weightLogRepository.FindByIdAndUserId(command.WeightLogId, CurrentUser.UserId)
            ?? throw WeightLogErrors.WeightLogNotFound();

        weightLog.Update(command.Weight, command.LogDate, command.Notes, command.WaistCm, command.ClearWaist);

        await using var transaction = await transactionManager.BeginAsync();
        if (!await weightLogRepository.Update(CurrentUser.UserId, weightLog)) throw WeightLogErrors.WeightLogNotFound();
        await transaction.CommitAsync();
    }
}
