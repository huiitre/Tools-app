namespace Tools.Api.Modules.Palworld.Common.Application.Ports;

public interface IPalLookupRepository
{
    // `pal.id` par tribe en majuscules : les sources n'écrivent pas toutes la tribe avec la même
    // casse (« BluePlatypus » dans le pak, « Blueplatypus » ailleurs).
    Task<Dictionary<string, long>> FindIdByTribeUpper();
}
