using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.Sync.Application.Usecases;

// Synchro manuelle des données de référence : TECH au minimum, ou clé d'API elite_dangerous:sync.
public sealed class SyncEliteReferenceDataUseCase(
    UseCaseAuthorizer authorizer,
    EliteReferenceSynchronizer synchronizer) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ApiKeyScope? RequiredScope => ApiKeyScope.EliteDangerousSync;

    public Task<EliteReferenceSyncReport> Execute() => synchronizer.Run();
}
