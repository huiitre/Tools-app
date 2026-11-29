using Tools.Api.Modules.Palworld.Catalog.Application.Views;

namespace Tools.Api.Modules.Palworld.Catalog.Application.Ports;

public interface IPalCatalogRepository
{
    Task<List<PalListItemView>> FindAll();
}

public interface IItemCatalogRepository
{
    Task<List<ItemCatalogView>> FindAll();
}

public interface IPassiveSkillCatalogRepository
{
    Task<List<PassiveSkillCatalogItemView>> FindAll();
}

public interface IMerchantCatalogRepository
{
    Task<List<MerchantView>> FindAll();
}
