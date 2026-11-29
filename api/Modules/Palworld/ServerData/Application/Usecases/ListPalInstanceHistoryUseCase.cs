using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Usecases;

// Un relevé par snapshot importé, du plus ancien au plus récent. Un Pal inconnu rend une liste vide.
public sealed class ListPalInstanceHistoryUseCase(
    UseCaseAuthorizer authorizer,
    IPalInstanceQueryRepository palInstanceQueryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<PalInstanceSnapshotView>> Execute(Guid instanceId)
    {
        return palInstanceQueryRepository.FindHistoryByInstanceId(instanceId);
    }
}
