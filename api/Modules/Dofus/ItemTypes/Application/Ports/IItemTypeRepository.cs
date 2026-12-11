using Tools.Api.Modules.Dofus.ItemTypes.Application.Views;

namespace Tools.Api.Modules.Dofus.ItemTypes.Application.Ports;

public interface IItemTypeRepository
{
    Task<List<ItemTypeView>> FindAllByGameVersionId(int gameVersionId);
}
