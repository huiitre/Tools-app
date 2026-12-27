using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Riot.Sync.Application.Services;

namespace Tools.Api.Modules.Riot.Sync.Application.Usecases;

// Synchronisation complète du catalogue Valorant depuis les assets locaux.
// L'ordre n'est pas négociable : les armes avant les skins, qui s'y rattachent, et les raretés
// avant tout le reste. Le tout dans une seule transaction — une passe interrompue au milieu
// laisserait des skins orphelins de leur arme.
//
// TECH, ou une clé d'API portant riot.valorant:sync (l'extracteur du NAS).
public sealed class SyncValorantUseCase(
    UseCaseAuthorizer authorizer,
    ValorantContentTierSynchronizer contentTierSynchronizer,
    ValorantWeaponSynchronizer weaponSynchronizer,
    ValorantSkinSynchronizer skinSynchronizer,
    ValorantBundleSynchronizer bundleSynchronizer,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ApiKeyScope? RequiredScope => ApiKeyScope.RiotValorantSync;

    public async Task<ValorantGlobalSyncReport> Execute()
    {
        await using var transaction = await transactionManager.BeginAsync();

        var contentTiers = await contentTierSynchronizer.Synchronize();
        var weapons = await weaponSynchronizer.Synchronize();
        var skins = await skinSynchronizer.Synchronize(weapons.WeaponAssetIdToDbId);
        var bundles = await bundleSynchronizer.Synchronize();

        await transaction.CommitAsync();

        return new ValorantGlobalSyncReport(contentTiers, weapons.Report, skins, bundles);
    }
}
