using Tools.Api.Modules.Health.Meals.Application.Ports;
using Tools.Api.Modules.Health.Meals.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Repas en mémoire. Reproduit ce que le SQL garantit : filtre sur le propriétaire et tri.
public sealed class InMemoryMealRepository : IMealRepository
{
    private readonly object gate = new();
    private readonly List<(long UserId, Meal Meal)> meals = [];
    private long nextId = 1;

    public Task<List<Meal>> FindAllByUserId(long userId)
    {
        lock (gate)
        {
            return Task.FromResult(meals
                .Where(entry => entry.UserId == userId)
                .Select(entry => entry.Meal)
                .OrderByDescending(meal => meal.EatenOn)
                .ThenByDescending(meal => meal.Moment)
                .ThenByDescending(meal => meal.Id)
                .Select(Copy)
                .ToList());
        }
    }

    public Task<Meal?> FindByIdAndUserId(long mealId, long userId)
    {
        lock (gate)
        {
            var found = meals.FirstOrDefault(entry => entry.UserId == userId && entry.Meal.Id == mealId);
            return Task.FromResult(found.Meal is null ? null : Copy(found.Meal));
        }
    }

    public Task<long> Create(long userId, Meal meal)
    {
        lock (gate)
        {
            var id = nextId++;
            meals.Add((userId, Meal.Rehydrate(id, meal.EatenOn, meal.Moment, meal.Description)));
            return Task.FromResult(id);
        }
    }

    public Task<bool> Update(long userId, Meal meal)
    {
        lock (gate)
        {
            var index = meals.FindIndex(entry => entry.UserId == userId && entry.Meal.Id == meal.Id);
            if (index < 0) return Task.FromResult(false);

            meals[index] = (userId, Copy(meal));
            return Task.FromResult(true);
        }
    }

    public Task<bool> Delete(long mealId, long userId)
    {
        lock (gate)
        {
            return Task.FromResult(meals.RemoveAll(entry => entry.UserId == userId && entry.Meal.Id == mealId) > 0);
        }
    }

    private static Meal Copy(Meal meal) => Meal.Rehydrate(meal.Id!.Value, meal.EatenOn, meal.Moment, meal.Description);
}
