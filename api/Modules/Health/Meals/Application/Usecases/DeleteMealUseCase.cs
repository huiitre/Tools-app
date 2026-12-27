using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Health.Meals.Application.Ports;

namespace Tools.Api.Modules.Health.Meals.Application.Usecases;

public sealed class DeleteMealUseCase(
    UseCaseAuthorizer authorizer,
    IMealRepository mealRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Health;

    public async Task Execute(long mealId)
    {
        await using var transaction = await transactionManager.BeginAsync();
        if (!await mealRepository.Delete(mealId, CurrentUser.UserId)) throw MealErrors.MealNotFound();
        await transaction.CommitAsync();
    }
}
