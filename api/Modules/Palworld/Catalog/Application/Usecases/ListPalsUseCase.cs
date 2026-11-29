using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Catalog.Application.Ports;
using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Application.Usecases;

// La Paldex entière en un appel : recherche et filtres se font côté navigateur.
public sealed class ListPalsUseCase(
    UseCaseAuthorizer authorizer,
    IPalCatalogRepository palCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<PalListItemView>> Execute()
    {
        return palCatalogRepository.FindAll();
    }
}
