using System.Text.Json;
using Tools.Api.Modules.Dofus.Sync.Application.Data;
using Tools.Api.Modules.Dofus.Sync.Application.Ports;

namespace Tools.Api.Modules.Dofus.Sync.Infrastructure;

// Fichiers Dofus 3 (dofus3/*.json). Les noms sont des identifiants de chaînes résolus dans
// languages/fr.json, relu à chaque synchronisation ; une chaîne absente devient « [missing-string:<id>] ».
public sealed class Dofus3AssetsSyncDataProvider(DofusAssetsReader assetsReader) : IDofus3SyncDataProvider
{
    // Booléens de MonsterData regroupés dans m_flags ; bit 2 = boss (déduit des données, couvre les boss de dungeons.json).
    private const int BossFlagBit = 2;
    // iconId du métier technique « Base » : pas un vrai métier.
    private const long NoJobIcon = -1;

    private Dictionary<long, string>? strings;

    public async Task<List<ItemTypeSyncData>> FetchItemTypes()
    {
        using var document = await Read("item_types.json");
        var result = new List<ItemTypeSyncData>();
        foreach (var data in document.RefIds())
            result.Add(new ItemTypeSyncData(data.Path("id").AsLong(), await Text(data.Path("nameId").AsLong()), data.Path("categoryId").AsLong()));
        return result;
    }

    // Les effets (EffectInstanceDice) partagent le fichier des objets : ils sont écartés.
    public async Task<List<DofusItemSyncData>> FetchItems()
    {
        using var document = await Read("items.json");
        var result = new List<DofusItemSyncData>();
        foreach (var reference in ((JsonElement?)document.RootElement).Path("references").Path("RefIds").Elements())
        {
            if (reference.Path("type").Path("class").AsText() == "EffectInstanceDice") continue;
            var data = reference.Path("data");
            result.Add(new DofusItemSyncData(
                data.Path("id").AsLong(),
                await Text(data.Path("nameId").AsLong()),
                data.Path("level").AsLong(),
                await Text(data.Path("descriptionId").AsLong()),
                data.Path("typeId").AsLong(),
                data.Path("iconId").AsLong()));
        }
        return result;
    }

    // Offrande : objectif de quête « apporter un objet » (objet = parameter1, quantité = parameter2).
    public async Task<List<AlmanaxSyncData>> FetchAlmanax()
    {
        using var almanaxDocument = await Read("almanax.json");
        using var objectiveDocument = await Read("quest_objectives.json");
        var objectiveById = new Dictionary<long, JsonElement>();
        foreach (var objective in objectiveDocument.RefIds("QuestObjectiveBringItemToNpcData"))
            objectiveById[objective.Path("id").AsLong()] = objective;

        var result = new List<AlmanaxSyncData>();
        foreach (var data in almanaxDocument.RefIds("AlmanaxCalendarData"))
        {
            long? itemId = null, itemQuantity = null;
            if (objectiveById.TryGetValue(data.Path("objectiveId").AsLong(), out var objective))
            {
                itemId = objective.Path("parameters").Path("parameter1").AsLong();
                itemQuantity = objective.Path("parameters").Path("parameter2").AsLong();
            }
            result.Add(new AlmanaxSyncData(
                data.Path("id").AsLong(),
                await Text(data.Path("nameId").AsLong()),
                await Text(data.Path("descId").AsLong()),
                data.Path("dates").Path("Array").Elements().Select(date => ((JsonElement?)date).AsText()).ToList(),
                itemId,
                itemQuantity));
        }
        return result;
    }

    public async Task<List<RecipeSyncData>> FetchRecipes()
    {
        using var document = await Read("recipes.json");
        var result = new List<RecipeSyncData>();
        foreach (var data in document.RefIds())
        {
            var itemId = data.Path("resultId").AsLong();
            var ingredients = data.Path("ingredientIds").Path("Array");
            var quantities = data.Path("quantities").Path("Array");
            if (ingredients?.ValueKind != JsonValueKind.Array || quantities?.ValueKind != JsonValueKind.Array)
                throw new InvalidOperationException($"Recette invalide pour resultId={itemId}");
            var ingredientIds = ingredients.Value.EnumerateArray().ToList();
            var quantityValues = quantities.Value.EnumerateArray().ToList();
            if (ingredientIds.Count != quantityValues.Count)
                throw new InvalidOperationException($"Mismatch ingredientIds/quantities pour resultId={itemId} ({ingredientIds.Count} vs {quantityValues.Count})");
            for (var i = 0; i < ingredientIds.Count; i++)
                result.Add(new RecipeSyncData(itemId, ((JsonElement?)ingredientIds[i]).AsLong(), ((JsonElement?)quantityValues[i]).AsLong()));
        }
        return result;
    }

    public async Task<List<AreaSyncData>> FetchAreas()
    {
        using var document = await Read("areas.json");
        var result = new List<AreaSyncData>();
        foreach (var data in document.RefIds("AreaData"))
            result.Add(new AreaSyncData(data.Path("id").AsLong(), await Text(data.Path("nameId").AsLong())));
        return result;
    }

    public async Task<List<SubareaSyncData>> FetchSubareas()
    {
        using var document = await Read("subareas.json");
        var result = new List<SubareaSyncData>();
        foreach (var data in document.RefIds("SubAreaData"))
            result.Add(new SubareaSyncData(data.Path("id").AsLong(), data.Path("areaId").AsLong(), await Text(data.Path("nameId").AsLong())));
        return result;
    }

    public async Task<List<MonsterSyncData>> FetchMonsters()
    {
        using var document = await Read("monsters.json");
        var result = new List<MonsterSyncData>();
        foreach (var data in document.RefIds("MonsterData"))
        {
            result.Add(new MonsterSyncData(
                data.Path("id").AsLong(),
                await Text(data.Path("nameId").AsLong()),
                data.Path("gfxId").AsLong(),
                data.Path("subareas").Path("Array").Elements().Select(subarea => ((JsonElement?)subarea).AsLong()).ToList(),
                data.Path("drops").Path("Array").Elements().Select(drop => drop.Path("objectId").AsLong()).ToList(),
                ((data.Path("m_flags").AsLong() >> BossFlagBit) & 1) == 1));
        }
        return result;
    }

    // Têtes exportées en img/class_head/Head_{id}{0 homme | 1 femme}.
    public async Task<List<BreedSyncData>> FetchBreeds()
    {
        using var document = await Read("breeds.json");
        var result = new List<BreedSyncData>();
        foreach (var data in document.RefIds("BreedData"))
        {
            var assetId = data.Path("id").AsLong();
            result.Add(new BreedSyncData(assetId, await Text(data.Path("shortNameId").AsLong()), assetId * 10, assetId * 10 + 1));
        }
        return result;
    }

    public async Task<List<JobSyncData>> FetchJobs()
    {
        using var document = await Read("jobs.json");
        var result = new List<JobSyncData>();
        foreach (var data in document.RefIds("JobData"))
        {
            var iconId = data.Path("iconId").AsLong();
            if (iconId == NoJobIcon) continue;
            result.Add(new JobSyncData(data.Path("id").AsLong(), await Text(data.Path("nameId").AsLong()), iconId));
        }
        return result;
    }

    private Task<JsonDocument> Read(string fileName) => assetsReader.Read("dofus3/" + fileName);

    private async Task<string> Text(long stringId)
    {
        strings ??= await LoadStrings();
        return strings.TryGetValue(stringId, out var text) ? text : $"[missing-string:{stringId}]";
    }

    private async Task<Dictionary<long, string>> LoadStrings()
    {
        using var document = await Read("languages/fr.json");
        var result = new Dictionary<long, string>();
        foreach (var entry in ((JsonElement?)document.RootElement).Path("entries").Fields())
            result[long.Parse(entry.Name)] = ((JsonElement?)entry.Value).AsText();
        return result;
    }
}
