using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.WeightLogs.Application.Ports;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Usecases;

public sealed class DeleteWeightLogUseCase(
    UseCaseAuthorizer authorizer,
    IWeightLogRepository weightLogRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task Execute(long weightLogId)
    {
        await using var transaction = await transactionManager.BeginAsync();
        if (!await weightLogRepository.Delete(weightLogId, CurrentUser.UserId)) throw WeightLogErrors.WeightLogNotFound();
        await transaction.CommitAsync();
    }
}
