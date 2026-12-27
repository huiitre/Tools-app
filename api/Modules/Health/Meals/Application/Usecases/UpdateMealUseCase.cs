using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.Meals.Application.Commands;
using Tools.Api.Modules.Health.Meals.Application.Ports;

namespace Tools.Api.Modules.Health.Meals.Application.Usecases;

public sealed class UpdateMealUseCase(
    UseCaseAuthorizer authorizer,
    IMealRepository mealRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task Execute(UpdateMealCommand command)
    {
        var meal = await mealRepository.FindByIdAndUserId(command.MealId, CurrentUser.UserId)
            ?? throw MealErrors.MealNotFound();

        meal.Update(command.EatenOn, command.Moment, command.Description);

        await using var transaction = await transactionManager.BeginAsync();
        if (!await mealRepository.Update(CurrentUser.UserId, meal)) throw MealErrors.MealNotFound();
        await transaction.CommitAsync();
    }
}
