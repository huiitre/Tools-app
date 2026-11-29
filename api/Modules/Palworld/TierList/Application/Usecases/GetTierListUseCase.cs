using Tools.Api.Modules.Core.Security.Application.Services;
using Tools.Api.Modules.Core.Security.Application.Usecases;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Palworld.TierList.Application.Ports;
using Tools.Api.Modules.Palworld.TierList.Application.Views;

namespace Tools.Api.Modules.Palworld.TierList.Application.Usecases;

// Classements par source, puis par catégorie, puis par tier (S à D, un tier inconnu en dernier).
public sealed class GetTierListUseCase(
    UseCaseAuthorizer authorizer,
    IPalTierRankingRepository rankingRepository
) : SecuredUseCase(authorizer)
{
    private static readonly string[] TierOrder = ["S", "A", "B", "C", "D"];

    protected override RoleCode RequiredRole => RoleCode.ReadOnly;
    protected override ModuleCode? RequiredModule => ModuleCode.Palworld;

    public async Task<Dictionary<string, Dictionary<string, List<TierGroupView>>>> Execute()
    {
        var rows = await rankingRepository.FindAll();

        return rows
            .GroupBy(row => row.Source)
            .ToDictionary(
                source => source.Key,
                source => source
                    .GroupBy(row => row.Category)
                    .ToDictionary(
                        category => category.Key,
                        category => category
                            .GroupBy(row => row.Tier)
                            .Select(tier => new TierGroupView(tier.Key, tier.Select(row => row.PalId).ToList()))
                            .OrderBy(group => TierRank(group.Tier))
                            .ToList()));
    }

    private static int TierRank(string tier)
    {
        var index = Array.IndexOf(TierOrder, tier);
        return index < 0 ? int.MaxValue : index;
    }
}
