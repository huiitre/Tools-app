using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Usecases;

// Les Pals rattachés à une base. Une base inconnue rend une liste vide.
public sealed class ListBasePalsUseCase(
    UseCaseAuthorizer authorizer,
    IPalInstanceQueryRepository palInstanceQueryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<PalInstanceSummaryView>> Execute(Guid baseId)
    {
        return palInstanceQueryRepository.FindByBaseId(baseId);
    }
}
