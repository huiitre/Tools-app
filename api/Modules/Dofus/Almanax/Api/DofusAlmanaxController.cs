using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Dofus.Almanax.Application.Usecases;
using Tools.Api.Modules.Dofus.Almanax.Application.Views;

namespace Tools.Api.Modules.Dofus.Almanax.Api;

[ApiController]
[Route("dofus/almanax")]
public class DofusAlmanaxController : ControllerBase
{
    [HttpGet]
    public Task<List<AlmanaxView>> Calendar([FromServices] GetAlmanaxCalendarUseCase getAlmanaxCalendarUseCase)
    {
        return getAlmanaxCalendarUseCase.Execute();
    }

    [HttpGet("subscriptions")]
    public Task<List<long>> MySubscriptions([FromServices] GetMyAlmanaxSubscriptionsUseCase getMyAlmanaxSubscriptionsUseCase)
    {
        return getMyAlmanaxSubscriptionsUseCase.Execute();
    }

    [HttpPost("subscriptions")]
    public async Task<IActionResult> Subscribe(
        [FromServices] AddAlmanaxSubscriptionUseCase addAlmanaxSubscriptionUseCase,
        AddAlmanaxSubscriptionRequest request
    )
    {
        await addAlmanaxSubscriptionUseCase.Execute(request.AlmanaxId, request.Date);

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpDelete("subscriptions/{almanaxId:long}")]
    public async Task<IActionResult> Unsubscribe(
        [FromServices] RemoveAlmanaxSubscriptionUseCase removeAlmanaxSubscriptionUseCase,
        [FromRoute] long almanaxId
    )
    {
        await removeAlmanaxSubscriptionUseCase.Execute(almanaxId);

        return NoContent();
    }

    [HttpPost("subscriptions/admin/sync")]
    public async Task<IActionResult> TriggerNotifications([FromServices] TriggerAlmanaxNotificationsUseCase triggerAlmanaxNotificationsUseCase)
    {
        await triggerAlmanaxNotificationsUseCase.Execute();

        return NoContent();
    }

    // Date : jour choisi dans le calendrier (AAAA-MM-JJ).
    public sealed record AddAlmanaxSubscriptionRequest(long? AlmanaxId, DateOnly? Date);
}
