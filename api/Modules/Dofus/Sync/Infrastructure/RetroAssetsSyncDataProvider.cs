using System.Text.Json;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;

namespace Tools.Api.Modules.Dofus.Sync.Infrastructure;

// Fichiers Dofus Retro (retro/*.json), noms déjà en français. items.json porte les types (« t ») et les objets (« u ») ;
// l'icône d'un objet est son identifiant.
public sealed class RetroAssetsSyncDataProvider(DofusAssetsReader assetsReader, ILogger<RetroAssetsSyncDataProvider> logger) : IRetroSyncDataProvider
{
    public async Task<List<ItemTypeSyncData>> FetchItemTypes()
    {
        using var document = await assetsReader.Read("retro/items.json");
        return ((JsonElement?)document.RootElement).Path("t").Fields()
            .Select(type => new ItemTypeSyncData(long.Parse(type.Name), type.Value.Path("n").AsText(), 0))
            .ToList();
    }

    public async Task<List<DofusItemSyncData>> FetchItems()
    {
        using var document = await assetsReader.Read("retro/items.json");
        return ((JsonElement?)document.RootElement).Path("u").Fields()
            .Select(item =>
            {
                var assetId = long.Parse(item.Name);
                return new DofusItemSyncData(assetId, item.Value.Path("n").AsText(), item.Value.Path("l").AsLong(),
                    item.Value.Path("d").AsText(), item.Value.Path("t").AsLong(), assetId);
            })
            .ToList();
    }

    // crafts.json : objet -> liste de paires [ingrédient, quantité].
    public async Task<List<RecipeSyncData>> FetchRecipes()
    {
        using var document = await assetsReader.Read("retro/crafts.json");
        var result = new List<RecipeSyncData>();
        foreach (var craft in ((JsonElement?)document.RootElement).Path("_root").Fields())
        {
            var itemId = long.Parse(craft.Name);
            if (craft.Value.ValueKind != JsonValueKind.Array)
            {
                logger.LogWarning("Recette ignorée : format invalide pour itemId={ItemId}", itemId);
                continue;
            }
            foreach (var pair in craft.Value.EnumerateArray())
            {
                if (pair.ValueKind == JsonValueKind.Array && pair.GetArrayLength() == 2)
                    result.Add(new RecipeSyncData(itemId, ((JsonElement?)pair[0]).AsLong(), ((JsonElement?)pair[1]).AsLong()));
                else
                    logger.LogWarning("Paire d'ingrédients mal formée pour la recette de l'itemId={ItemId}", itemId);
            }
        }
        return result;
    }
}
