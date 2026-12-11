using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Usecases;

public sealed class GetMyAlmanaxSubscriptionsUseCase(
    UseCaseAuthorizer authorizer,
    IAlmanaxSubscriptionRepository subscriptionRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task<List<long>> Execute() => subscriptionRepository.FindAlmanaxIds(CurrentUser.UserId);
}
