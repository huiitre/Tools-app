namespace Tools.Api.Modules.Health.Meals.Application.Commands;

// Champ null = inchangé.
public sealed record UpdateMealCommand(
    long MealId,
    DateOnly? EatenOn,
    string? Moment,
    string? Description);
