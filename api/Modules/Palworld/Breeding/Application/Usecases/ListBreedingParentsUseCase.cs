using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Usecases;

// Tous les couples qui donnent cette espèce. L'index est recalculé à chaque appel (voir
// BreedingIndexBuilder) : moins d'une seconde, aucun cache à invalider.
public sealed class ListBreedingParentsUseCase(
    UseCaseAuthorizer authorizer,
    IBreedingCatalogRepository breedingCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<BreedingCombinationView>> Execute(long childPalId) =>
        BreedingCombinations.Find(breedingCatalogRepository, pair => pair.ChildPalId == childPalId);
}
