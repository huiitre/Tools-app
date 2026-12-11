using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.WeightLogs.Application.Ports;
using Tools.Api.Modules.Health.WeightLogs.Application.Views;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Usecases;

public sealed class ListMyWeightLogsUseCase(
    UseCaseAuthorizer authorizer,
    IWeightLogRepository weightLogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task<List<WeightLogView>> Execute()
    {
        var weightLogs = await weightLogRepository.FindAllByUserId(CurrentUser.UserId);

        return weightLogs.Select(WeightLogView.From).ToList();
    }
}
