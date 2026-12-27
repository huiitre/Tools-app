using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.WeightLogs.Application.Commands;
using Tools.Api.Modules.Health.WeightLogs.Application.Ports;
using Tools.Api.Modules.Health.WeightLogs.Domain;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Usecases;

public sealed class CreateWeightLogUseCase(
    UseCaseAuthorizer authorizer,
    IWeightLogRepository weightLogRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task<long> Execute(CreateWeightLogCommand command)
    {
        var weightLog = WeightLog.Create(command.Weight, command.LogDate, command.Notes, command.WaistCm);

        await using var transaction = await transactionManager.BeginAsync();
        var weightLogId = await weightLogRepository.Create(CurrentUser.UserId, weightLog);
        await transaction.CommitAsync();

        return weightLogId;
    }
}
