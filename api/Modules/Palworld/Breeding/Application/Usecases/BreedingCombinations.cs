using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Usecases;

internal static class BreedingCombinations
{
    public static async Task<List<BreedingCombinationView>> Find(
        IBreedingCatalogRepository breedingCatalogRepository,
        Func<BreedingPairResult, bool> filter)
    {
        var allPals = await breedingCatalogRepository.FindAllPals();
        var byId = allPals.ToDictionary(pal => pal.Id);
        var exceptions = await breedingCatalogRepository.FindAllExceptions();

        return BreedingIndexBuilder.BuildAll(allPals, exceptions)
            .Where(filter)
            .Select(pair => BreedingCombinationView.From(
                byId.GetValueOrDefault(pair.ParentAPalId),
                byId.GetValueOrDefault(pair.ParentBPalId),
                byId.GetValueOrDefault(pair.ChildPalId),
                pair))
            .ToList();
    }
}
