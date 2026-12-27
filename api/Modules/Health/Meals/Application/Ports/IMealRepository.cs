using Tools.Api.Modules.Health.Meals.Domain;

namespace Tools.Api.Modules.Health.Meals.Application.Ports;

// Chaque méthode porte le userId : le repas d'un autre est introuvable, jamais modifiable.
public interface IMealRepository
{
    // Les jours les plus récents d'abord ; dans un jour, le dernier moment d'abord.
    Task<List<Meal>> FindAllByUserId(long userId);
    Task<Meal?> FindByIdAndUserId(long mealId, long userId);

    Task<long> Create(long userId, Meal meal);
    Task<bool> Update(long userId, Meal meal);
    Task<bool> Delete(long mealId, long userId);
}
