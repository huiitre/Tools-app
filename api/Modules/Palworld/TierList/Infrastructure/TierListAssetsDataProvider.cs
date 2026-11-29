using Tools.Api.Modules.Palworld.Common.Infrastructure;
using Tools.Api.Modules.Palworld.TierList.Application.Data;
using Tools.Api.Modules.Palworld.TierList.Application.Ports;

namespace Tools.Api.Modules.Palworld.TierList.Infrastructure;

public sealed class TierListAssetsDataProvider(PalworldAssetsReader assetsReader) : ITierListDataProvider
{
    public async Task<List<TierListSourceData>> FetchAll()
    {
        var root = await assetsReader.Read("tierlists.json");

        return root.Items()
            .Select(source => new TierListSourceData(
                source.Text("source"),
                source.Child("categories").Fields()
                    .Select(category => new KeyValuePair<string, List<TierEntryData>>(
                        category.Name,
                        category.Value.Items()
                            .Select(pal => new TierEntryData(pal.Text("tier"), pal.Text("tribe")))
                            .ToList()))
                    .ToList()))
            .ToList();
    }
}
