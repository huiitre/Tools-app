using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Ports;
using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.ItemTypes.Application.Usecases;

public sealed class ListItemTypesUseCase(
    UseCaseAuthorizer authorizer,
    IItemTypeRepository itemTypeRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<ItemTypeView>> Execute(int gameVersionId)
    {
        return itemTypeRepository.FindAllByGameVersionId(gameVersionId);
    }
}
