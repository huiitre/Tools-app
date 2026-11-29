using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Ports;

public interface IBreedingCatalogRepository
{
    Task<List<BreedingPal>> FindAllPals();

    Task<List<BreedingExceptionEntry>> FindAllExceptions();
}
