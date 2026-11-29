using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Application.Usecases;

// Le catalogue des talents passifs affichables.
public sealed class ListPassiveSkillsUseCase(
    UseCaseAuthorizer authorizer,
    IPassiveSkillCatalogRepository passiveSkillCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<PassiveSkillCatalogItemView>> Execute()
    {
        return passiveSkillCatalogRepository.FindAll();
    }
}
