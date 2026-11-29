using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.Common.Application.Ports;
using Tools.Api.Modules.Palworld.TierList.Application.Data;
using Tools.Api.Modules.Palworld.TierList.Application.Ports;

namespace Tools.Api.Modules.Palworld.TierList.Application.Usecases;

// Recharge les classements depuis tierlists.json. Une entrée dont la tribe ne correspond à aucun
// Pal est comptée, jamais importée.
public sealed class SyncTierListUseCase(
    UseCaseAuthorizer authorizer,
    ITierListDataProvider dataProvider,
    IPalLookupRepository palLookupRepository,
    IPalTierRankingRepository rankingRepository,
    ITransactionManager transactionManager
) : SecuredUseCase(authorizer)
{
    protected override RoleCode RequiredRole => RoleCode.Tech;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<TierListSyncReport> Execute()
    {
        var sources = await dataProvider.FetchAll();

        // Un fichier vide effacerait tout le classement : une extraction ratée ne doit rien supprimer.
        if (sources.Count == 0)
        {
            throw AppException.Unavailable(
                "PALWORLD_ASSET_EMPTY",
                "Le fichier tierlists.json ne contient aucune entrée : synchronisation interrompue.");
        }

        var palIdByTribeUpper = await palLookupRepository.FindIdByTribeUpper();

        var rows = new List<PalTierRankingRecord>();
        var unmatched = 0;
        foreach (var source in sources)
        {
            foreach (var (category, entries) in source.Categories)
            {
                foreach (var entry in entries)
                {
                    if (entry.Tribe is null || !palIdByTribeUpper.TryGetValue(entry.Tribe.ToUpperInvariant(), out var palId))
                    {
                        unmatched++;
                        continue;
                    }

                    rows.Add(new PalTierRankingRecord(palId, category, source.Source!, entry.Tier!));
                }
            }
        }

        await using var transaction = await transactionManager.BeginAsync();
        await rankingRepository.ReplaceAll(rows);
        await transaction.CommitAsync();

        return new TierListSyncReport(rows.Count, unmatched);
    }
}
