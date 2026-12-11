using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Dofus.Almanax.Application.Services;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Usecases;

// Déclenchement manuel de la passe quotidienne ; côté Java, la route n'était protégée par rien.
public sealed class TriggerAlmanaxNotificationsUseCase(
    UseCaseAuthorizer authorizer,
    AlmanaxSubscriptionNotifier notifier
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Admin;
    protected override ModuleCode? RequiredModule => ModuleCode.Dofus;

    public Task Execute() => notifier.ProcessToday();
}
