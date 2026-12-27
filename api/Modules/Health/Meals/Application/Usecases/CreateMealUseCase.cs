using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.Meals.Application.Commands;
using Tools.Api.Modules.Health.Meals.Application.Ports;
using Tools.Api.Modules.Health.Meals.Domain;

namespace Tools.Api.Modules.Health.Meals.Application.Usecases;

public sealed class CreateMealUseCase(
    UseCaseAuthorizer authorizer,
    IMealRepository mealRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task<long> Execute(CreateMealCommand command)
    {
        var meal = Meal.Create(command.EatenOn, command.Moment, command.Description);

        await using var transaction = await transactionManager.BeginAsync();
        var mealId = await mealRepository.Create(CurrentUser.UserId, meal);
        await transaction.CommitAsync();

        return mealId;
    }
}
