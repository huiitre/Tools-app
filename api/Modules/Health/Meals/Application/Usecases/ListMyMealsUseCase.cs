using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.Meals.Application.Ports;
using Tools.Api.Modules.Health.Meals.Application.Views;

namespace Tools.Api.Modules.Health.Meals.Application.Usecases;

public sealed class ListMyMealsUseCase(
    UseCaseAuthorizer authorizer,
    IMealRepository mealRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task<List<MealView>> Execute()
    {
        var meals = await mealRepository.FindAllByUserId(CurrentUser.UserId);

        return meals.Select(MealView.From).ToList();
    }
}
