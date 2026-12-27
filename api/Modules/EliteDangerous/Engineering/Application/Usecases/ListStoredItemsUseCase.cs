using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Usecases;

// Matériaux et marchandises du jeu : nom, famille et grade de ce que le commandant a à bord.
public sealed class ListStoredItemsUseCase(
    UseCaseAuthorizer authorizer,
    IEngineeringCatalogue catalogue
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.EliteDangerous;

    public Task<List<StoredItem>> Execute() => catalogue.FindStoredItems();
}
