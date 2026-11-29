using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Usecases;

// Tout ce que le serveur possède : guildes, et chaque Pal présent rattaché à une espèce connue.
public sealed class GetServerInventoryUseCase(
    UseCaseAuthorizer authorizer,
    IServerInventoryQueryRepository inventoryQueryRepository,
    IGuildQueryRepository guildQueryRepository
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<ServerDataInventoryView> Execute()
    {
        var lastSyncedAt = await inventoryQueryRepository.FindLastSyncedAt();
        var pals = await inventoryQueryRepository.FindPresentPals();
        var guilds = await guildQueryRepository.FindAllWithMembersAndBases();

        return new ServerDataInventoryView(lastSyncedAt, guilds, pals);
    }
}
