using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tools.Api.Modules.Palworld.Breeding.Application.Usecases;
using Tools.Api.Modules.Palworld.Breeding.Application.Views;

namespace Tools.Api.Modules.Palworld.Breeding.Api;

// Calculateur de reproduction. Les identifiants sont les `pal.id` de /palworld/pals.
[ApiController]
[Route("palworld/breeding")]
public sealed class PalworldBreedingController : ControllerBase
{
    [HttpGet("result")]
    public Task<BreedingResultView> GetResult(
        [FromServices] GetBreedingResultUseCase getBreedingResultUseCase,
        [FromQuery, BindRequired] long parentA,
        [FromQuery, BindRequired] long parentB,
        [FromQuery] string? genderA,
        [FromQuery] string? genderB
    )
    {
        return getBreedingResultUseCase.Execute(parentA, genderA, parentB, genderB);
    }

    [HttpGet("parents")]
    public Task<List<BreedingCombinationView>> ListParents(
        [FromServices] ListBreedingParentsUseCase listBreedingParentsUseCase,
        [FromQuery(Name = "child"), BindRequired] long childId
    )
    {
        return listBreedingParentsUseCase.Execute(childId);
    }

    [HttpGet("as-parent")]
    public Task<List<BreedingCombinationView>> ListAsParent(
        [FromServices] ListBreedingAsParentUseCase listBreedingAsParentUseCase,
        [FromQuery(Name = "pal"), BindRequired] long palId
    )
    {
        return listBreedingAsParentUseCase.Execute(palId);
    }

    [HttpGet("rules")]
    public Task<List<BreedingRuleView>> ListRules(
        [FromServices] ListBreedingRulesUseCase listBreedingRulesUseCase
    )
    {
        return listBreedingRulesUseCase.Execute();
    }
}
