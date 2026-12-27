using Microsoft.AspNetCore.Mvc;
using Tools.Api.Modules.Health.Meals.Application.Commands;
using Tools.Api.Modules.Health.Meals.Application.Usecases;
using Tools.Api.Modules.Health.Meals.Application.Views;

namespace Tools.Api.Modules.Health.Meals.Api;

// Repas de l'appelant.
[ApiController]
[Route("meals")]
public class MealController : ControllerBase
{
    [HttpGet]
    public Task<List<MealView>> List(
        [FromServices] ListMyMealsUseCase listMyMealsUseCase
    )
    {
        return listMyMealsUseCase.Execute();
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] CreateMealUseCase createMealUseCase,
        MealRequest request
    )
    {
        await createMealUseCase.Execute(new CreateMealCommand(
            request.EatenOn, request.Moment, request.Description));

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPatch("{mealId:long}")]
    public async Task<IActionResult> Update(
        [FromServices] UpdateMealUseCase updateMealUseCase,
        [FromRoute] long mealId,
        MealRequest request
    )
    {
        await updateMealUseCase.Execute(new UpdateMealCommand(
            mealId, request.EatenOn, request.Moment, request.Description));

        return NoContent();
    }

    [HttpDelete("{mealId:long}")]
    public async Task<IActionResult> Delete(
        [FromServices] DeleteMealUseCase deleteMealUseCase,
        [FromRoute] long mealId
    )
    {
        await deleteMealUseCase.Execute(mealId);

        return NoContent();
    }

    public sealed record MealRequest(DateOnly? EatenOn, string? Moment, string? Description);
}
