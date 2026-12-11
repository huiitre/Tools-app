using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Usecases;

public sealed class RemoveAlmanaxSubscriptionUseCase(
    UseCaseAuthorizer authorizer,
    IAlmanaxSubscriptionRepository subscriptionRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.User;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public async Task Execute(long almanaxId)
    {
        await using var transaction = await transactionManager.BeginAsync();
        if (await subscriptionRepository.Remove(CurrentUser.UserId, almanaxId) == 0)
            throw AppException.NotFound("ALMANAX_SUBSCRIPTION_NOT_FOUND", "ALMANAX_SUBSCRIPTION_NOT_FOUND");
        await transaction.CommitAsync();
    }
}
