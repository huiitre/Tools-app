using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Usecases;

// Les combinaisons fixes brutes : le Path Finder du front s'en sert pour calculer lui-même.
public sealed class ListBreedingRulesUseCase(
    UseCaseAuthorizer authorizer,
    IBreedingCatalogRepository breedingCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<List<BreedingRuleView>> Execute()
    {
        var exceptions = await breedingCatalogRepository.FindAllExceptions();

        return exceptions
            .Select(e => new BreedingRuleView(
                e.ParentAPalId, GenderCodes.ToCode(e.ParentAGender),
                e.ParentBPalId, GenderCodes.ToCode(e.ParentBGender),
                e.ChildPalId))
            .ToList();
    }
}
