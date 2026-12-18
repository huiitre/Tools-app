using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Bourse.Instruments.Application.Usecases;
using Tools.Api.Modules.Bourse.Instruments.Application.Views;

namespace Tools.Api.Modules.Bourse.Instruments.Api;

// Instruments suivis par l'appelant : détenus ou à comparer.
[ApiController]
[Route("bourse/instruments")]
public class BourseInstrumentsController : ControllerBase
{
    [HttpGet]
    public Task<List<InstrumentView>> List([FromServices] ListMyInstrumentsUseCase useCase) => useCase.Execute();

    [HttpPost]
    public async Task<IActionResult> Follow(
        [FromServices] FollowInstrumentUseCase useCase,
        FollowInstrumentRequest request,
        CancellationToken cancellationToken)
    {
        var instrument = await useCase.Execute(request.Isin, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, instrument);
    }

    [HttpDelete("{instrumentId:long}")]
    public async Task<IActionResult> Unfollow([FromServices] UnfollowInstrumentUseCase useCase, [FromRoute] long instrumentId)
    {
        await useCase.Execute(instrumentId);
        return NoContent();
    }

    public sealed record FollowInstrumentRequest([Required] string Isin);
}
