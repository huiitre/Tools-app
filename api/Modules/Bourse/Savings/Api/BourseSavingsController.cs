using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Bourse.Savings.Application.Usecases;
using Tools.Api.Modules.Bourse.Savings.Application.Views;

namespace Tools.Api.Modules.Bourse.Savings.Api;

// Livrets réglementés servant de comparaison, et l'historique de leurs taux.
[ApiController]
[Route("bourse/savings")]
public class BourseSavingsController : ControllerBase
{
    [HttpGet]
    public Task<List<SavingsProductView>> List([FromServices] ListSavingsProductsUseCase useCase) => useCase.Execute();

    [HttpPut("{productCode}/rates")]
    public async Task<IActionResult> SetRate(
        [FromServices] SetSavingsRateUseCase useCase,
        [FromRoute] string productCode,
        SetRateRequest request)
    {
        await useCase.Execute(new SetSavingsRateCommand(productCode, request.EffectiveFrom, request.Rate));
        return NoContent();
    }

    public sealed record SetRateRequest(DateOnly? EffectiveFrom, decimal? Rate);
}
