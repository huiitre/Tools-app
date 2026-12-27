using Tools.Api.Modules.Health.Meals.Domain;

namespace Tools.Api.Modules.Health.Meals.Application.Views;

public sealed record MealView(
    long Id,
    DateOnly EatenOn,
    string Moment,
    string Description)
{
    public static MealView From(Meal meal) => new(
        meal.Id!.Value,
        meal.EatenOn,
        meal.Moment.ToString(),
        meal.Description);
}
