using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Application.Usecases;

public sealed class RecordSamplesUseCase(
    UseCaseAuthorizer authorizer,
    IExobioHistoryRepository exobioHistoryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<int> Execute(Commander commander, IReadOnlyList<ExobioSample> items)
    {
        ExobioBatch.EnsureSize(items.Count);

        return exobioHistoryRepository.SaveSamples(CurrentUser.UserId, commander, items);
    }
}
