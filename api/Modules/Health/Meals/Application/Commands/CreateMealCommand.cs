namespace Tools.Api.Modules.Health.Meals.Application.Commands;

public sealed record CreateMealCommand(
    DateOnly? EatenOn,
    string? Moment,
    string? Description);
