using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Usecases;

// Miroir du précédent : tous les couples où l'espèce figure comme l'un des deux parents.
public sealed class ListBreedingAsParentUseCase(
    UseCaseAuthorizer authorizer,
    IBreedingCatalogRepository breedingCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<List<BreedingCombinationView>> Execute(long parentPalId) =>
        BreedingCombinations.Find(
            breedingCatalogRepository,
            pair => pair.ParentAPalId == parentPalId || pair.ParentBPalId == parentPalId);
}
