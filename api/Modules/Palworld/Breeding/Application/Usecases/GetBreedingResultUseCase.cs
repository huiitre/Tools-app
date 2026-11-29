using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Breeding.Application.Ports;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;
using Tools.Api.Modules.Palworld.Breeding.Domain;

namespace Tools.Api.Modules.Palworld.Breeding.Application.Usecases;

// Enfant d'un couple d'espèces, sexes facultatifs : ils ne comptent que pour les combinaisons fixes
// qui en dépendent.
public sealed class GetBreedingResultUseCase(
    UseCaseAuthorizer authorizer,
    IBreedingCatalogRepository breedingCatalogRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<BreedingResultView> Execute(long parentAId, string? genderACode, long parentBId, string? genderBCode)
    {
        var genderA = BreedingErrors.ParseGender(genderACode);
        var genderB = BreedingErrors.ParseGender(genderBCode);

        var allPals = await breedingCatalogRepository.FindAllPals();
        var byId = allPals.ToDictionary(pal => pal.Id);

        var parentA = byId.GetValueOrDefault(parentAId) ?? throw BreedingErrors.SpeciesNotFound(parentAId);
        var parentB = byId.GetValueOrDefault(parentBId) ?? throw BreedingErrors.SpeciesNotFound(parentBId);

        var exceptions = await breedingCatalogRepository.FindAllExceptions();
        var computation = BreedingEngine.Compute(parentA, genderA, parentB, genderB, exceptions, allPals);

        return BreedingResultView.From(parentA, parentB, byId.GetValueOrDefault(computation.ChildPalId), computation);
    }
}
