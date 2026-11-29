using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.ServerData.Application.Data;
using Tools.Api.Modules.Palworld.ServerData.Application.Services;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Usecases;

// Déclenchement manuel de l'import que la tâche de fond lance toutes les 5 minutes.
public sealed class ImportServerSnapshotsUseCase(
    UseCaseAuthorizer authorizer,
    ServerSnapshotImporter importer
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public Task<ServerDataSyncReport> Execute()
    {
        return importer.Run();
    }
}
