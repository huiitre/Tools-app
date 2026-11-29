using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Application.Usecases;

// Les objets qui ont un prix en or, avec l'indication « vendu par un marchand ».
public sealed class ListItemsUseCase(
    UseCaseAuthorizer authorizer,
    IItemCatalogRepository itemCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<ItemCatalogView>> Execute()
    {
        return itemCatalogRepository.FindAll();
    }
}
