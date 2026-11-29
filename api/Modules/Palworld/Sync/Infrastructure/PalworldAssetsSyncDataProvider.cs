using System.Globalization;
using System.Text;
using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Palworld.Common.Infrastructure;
using Tools.Api.Modules.Palworld.Sync.Application.Data;
using Tools.Api.Modules.Palworld.Sync.Application.Ports;
using Tools.Api.Modules.Palworld.Sync.Domain;

namespace Tools.Api.Modules.Palworld.Sync.Infrastructure;

// Lit les fichiers de l'extracteur Palworld (pak du client Steam) et les traduit dans le
// vocabulaire de la base.
//
// L'extracteur ne donne que des identifiants de chaînes (« PAL_NAME_x ») : ils sont résolus ici
// avec strings.json et strings_descriptions.json. Une chaîne absente devient
// « [missing-string:<id>] », visible plutôt que silencieuse.
public sealed class PalworldAssetsSyncDataProvider(
    PalworldAssetsReader assetsReader,
    PalworldAssetUrlBuilder urlBuilder) : IPalworldSyncDataProvider
{
    // Catégories du pak -> slugs de work_suitability.json : deux vocabulaires sans rapport.
    // « OilExtraction » n'a aucun équivalent ; aucun Pal ne l'a au-dessus de 0 à ce jour.
    private static readonly Dictionary<string, string> WorkSuitabilitySlugByPakCategory = new()
    {
        ["EmitFlame"] = "Kindling",
        ["Watering"] = "Watering",
        ["Seeding"] = "Planting",
        ["GenerateElectricity"] = "Generating_Electricity",
        ["Handcraft"] = "Handiwork",
        ["Collection"] = "Gathering",
        ["Deforest"] = "Lumbering",
        ["Mining"] = "Mining",
        ["ProductMedicine"] = "Medicine_Production",
        ["Cool"] = "Cooling",
        ["Transport"] = "Transporting",
        ["MonsterFarm"] = "Farming"
    };

    private const string PakWorkSuitabilityEnumPrefix = "EPalWorkSuitability::";
    private const string DisplayablePassiveCategory = "EPalPassiveCategory::SortDisplayable";

    private Dictionary<string, string>? strings;
    private Dictionary<string, string>? descriptions;
    private DateTime? generatedAt;

    public async Task<List<ItemSyncData>> FetchItems()
    {
        var root = await assetsReader.Read("items.json");
        var result = new List<ItemSyncData>();

        foreach (var item in root.Items())
        {
            var slug = item.Text("id")!;
            var icon = item.Text("icon");

            // Un objet sur quatre n'a pas de nom dans le jeu : la clé conventionnelle donne le
            // marqueur « [missing-string:…] » plutôt qu'un null refusé par la base.
            result.Add(new ItemSyncData(
                slug,
                (await GetString(item.Text("nameStringId") ?? $"ITEM_NAME_{slug}"))!,
                icon is null ? null : urlBuilder.FromRelativePath(icon),
                item.Int("price"),
                item.Int("maxStackCount"),
                item.Text("category")));
        }

        return result;
    }

    public async Task<List<ElementSyncData>> FetchElements()
    {
        var root = await assetsReader.Read("elements.json");
        var result = new List<ElementSyncData>();

        foreach (var element in root.Items())
        {
            var externalCode = element.Text("id")!;
            result.Add(new ElementSyncData(
                externalCode,
                element.Text("code"),
                element.Text("palElementType"),
                await GetString(element.Text("nameStringId")),
                urlBuilder.Element(externalCode)));
        }

        return result;
    }

    public async Task<List<WorkSuitabilitySyncData>> FetchWorkSuitabilities()
    {
        var root = await assetsReader.Read("work_suitability.json");
        var result = new List<WorkSuitabilitySyncData>();

        foreach (var workSuitability in root.Items())
        {
            var externalCode = workSuitability.Text("id")!;
            result.Add(new WorkSuitabilitySyncData(
                externalCode,
                workSuitability.Text("slug"),
                await GetString(workSuitability.Text("nameStringId")),
                urlBuilder.WorkSuitability(externalCode)));
        }

        return result;
    }

    public async Task<List<WorkPrioritySyncData>> FetchWorkPriorities()
    {
        var root = await assetsReader.Read("work_priority.json");
        var result = new List<WorkPrioritySyncData>();

        foreach (var workPriority in root.Items())
        {
            result.Add(new WorkPrioritySyncData(
                workPriority.Text("code")!,
                await GetString(workPriority.Text("nameStringId")),
                null,
                workPriority.Text("workSuitabilitySlug"),
                workPriority.IntOr("priority", 0)));
        }

        return result;
    }

    public async Task<List<SkillSyncData>> FetchSkills()
    {
        var root = await assetsReader.Read("skills.json");
        var fetchedAt = await GeneratedAt();
        var result = new List<SkillSyncData>();

        foreach (var skill in root.Items())
        {
            var slug = skill.Text("id")!;
            var nameStringId = skill.Text("name");
            var descriptionStringId = skill.Text("description");

            // Compétences sans nom traduit (environnementales, cachées) : l'identifiant brut, la
            // colonne est NOT NULL. Pas d'icône ni d'effet de statut : le pak n'a rien d'équivalent
            // (« strength » est une catégorie de puissance, pas un effet).
            result.Add(new SkillSyncData(
                slug,
                skill.Text("category"),
                nameStringId is null ? slug : (await GetString(nameStringId))!,
                null,
                skill.Text("element"),
                skill.Decimal("coolTime"),
                skill.Int("power"),
                null,
                descriptionStringId is null ? null : await GetDescription(descriptionStringId),
                null,
                skill.GetRawText(),
                fetchedAt));
        }

        return result;
    }

    public async Task<List<PassiveSkillSyncData>?> FetchDisplayablePassiveSkills()
    {
        if (await assetsReader.TryRead("passive_skills.json") is not { } root) return null;

        var result = new List<PassiveSkillSyncData>();
        foreach (var passiveSkill in root.Items())
        {
            var raw = passiveSkill.Child("raw");
            if (raw?.Text("Category") != DisplayablePassiveCategory) continue;

            var id = passiveSkill.Text("id");
            if (string.IsNullOrWhiteSpace(id)) continue;

            var rank = passiveSkill.IntOr("rank", 0);
            result.Add(new PassiveSkillSyncData(
                id,
                await GetString(passiveSkill.Text("name")),
                await GetDescription(passiveSkill.Text("description")),
                rank,
                rank < 0,
                raw.Value.BoolOr("AddWorldTreePal", false),
                urlBuilder.PassiveSkillRank(rank),
                raw.Value.GetRawText()));
        }

        return result;
    }

    public async Task<List<PalSyncData>> FetchPals()
    {
        var root = await assetsReader.Read("pals.json");
        var fetchedAt = await GeneratedAt();
        var result = new List<PalSyncData>();

        foreach (var pal in root.Items())
        {
            var tribe = pal.Text("id")!;
            var stats = pal.Child("stats");
            var movement = pal.Child("movement");
            var bestPakCategory = BestWorkSuitabilityPakCategory(pal.Child("raw"));

            result.Add(new PalSyncData(
                tribe,
                pal.Int("paldexIndex"),
                await GetString(pal.Text("name")),
                pal.Text("size"),
                pal.Int("rarity"),
                stats?.Int("hp"),
                stats?.Int("meleeAttack"),
                stats?.Int("defense"),
                stats?.Int("craftSpeed"),
                stats?.Int("support"),
                movement?.Int("run"),
                movement?.Int("rideSprint"),
                pal.Decimal("captureRateCorrect"),
                pal.Decimal("maleProbability"),
                pal.Int("combiRank"),
                pal.Int("combiDuplicatePriority"),
                pal.BoolOr("ignoreCombi", false),
                pal.Int("price"),
                bestPakCategory is null ? null : WorkSuitabilitySlugByPakCategory.GetValueOrDefault(bestPakCategory, bestPakCategory),
                urlBuilder.Pal(tribe),
                await GetDescription(pal.Text("description")),
                // Valeurs brutes EPalElementType (« Leaf »), jointes par elements.json[].palElementType.
                pal.Child("elementTypes").Items()
                    .Select((element, order) => new PalElementSyncData(PalworldJson.AsText(element), order))
                    .ToList(),
                WorkSuitabilities(pal.Child("workSuitability"), bestPakCategory),
                // Jointure par « id » (« PoisonFog ») : c'est le slug de la compétence.
                pal.Child("activeSkills").Items()
                    .Select((skill, order) => new PalActiveSkillSyncData(skill.Text("id"), skill.IntOr("level", 0), order))
                    .ToList(),
                await PassiveSkills(pal.Child("passiveSkills")),
                Drops(pal.Child("drops")),
                pal.GetRawText(),
                fetchedAt));
        }

        return result;
    }

    public async Task<List<BreedingExceptionSyncData>> FetchBreedingExceptions()
    {
        var root = await assetsReader.Read("breeding.json");

        return root.Items()
            .Select(entry =>
            {
                var parentA = entry.Child("parentA");
                var parentB = entry.Child("parentB");
                return new BreedingExceptionSyncData(
                    parentA?.Text("tribe"),
                    parentA?.Text("gender"),
                    parentB?.Text("tribe"),
                    parentB?.Text("gender"),
                    entry.Text("child"));
            })
            .ToList();
    }

    public async Task<List<MerchantSyncData>> FetchMerchants()
    {
        var root = await assetsReader.Read("merchants.json");
        var result = new List<MerchantSyncData>();

        foreach (var merchant in root.Items())
        {
            var nameStringId = merchant.Text("nameStringId");
            var portrait = merchant.Text("portrait");

            result.Add(new MerchantSyncData(
                merchant.Text("id")!,
                merchant.Text("code"),
                nameStringId is null ? null : await GetString(nameStringId),
                portrait is null ? null : urlBuilder.FromRelativePath(portrait),
                merchant.Int("restockMinute"),
                merchant.Text("currencyItemId"),
                merchant.Child("offers").Items()
                    .Select(offer => new MerchantOfferSyncData(
                        offer.Text("itemId"),
                        offer.IntOr("price", 0),
                        offer.IntOr("quantityPerPurchase", 1),
                        // « OnlyPurchaseOne » -> « ONLY_PURCHASE_ONE », la contrainte CHECK de la base.
                        ToSnakeUpper(offer.Text("productType"))))
                    .ToList()));
        }

        return result;
    }

    private static string? BestWorkSuitabilityPakCategory(JsonElement? raw)
    {
        var value = raw?.Text("BestWorkSuitability");
        if (value is null) return null;

        return value.StartsWith(PakWorkSuitabilityEnumPrefix, StringComparison.Ordinal)
            ? value[PakWorkSuitabilityEnumPrefix.Length..]
            : value;
    }

    // Le pak liste les 13 catégories pour chaque Pal, à 0 pour celles qu'il n'a pas : seules les
    // aptitudes réelles (niveau > 0) sont gardées.
    private static List<PalWorkSuitabilitySyncData> WorkSuitabilities(JsonElement? node, string? bestPakCategory)
    {
        var levelByPakCategory = new List<KeyValuePair<string, int>>();
        foreach (var workSuitability in node.Items())
        {
            var level = workSuitability.IntOr("level", 0);
            if (level <= 0) continue;

            var category = workSuitability.Text("category")!;
            var existing = levelByPakCategory.FindIndex(entry => entry.Key == category);
            if (existing >= 0) levelByPakCategory[existing] = new(category, level);
            else levelByPakCategory.Add(new(category, level));
        }

        var maxLevelByPakCategory = WorkSuitabilityMaxLevelCalculator.ComputeMaxLevels(bestPakCategory, levelByPakCategory);

        return levelByPakCategory
            .Select(entry => new PalWorkSuitabilitySyncData(
                WorkSuitabilitySlugByPakCategory.GetValueOrDefault(entry.Key, entry.Key),
                entry.Value,
                maxLevelByPakCategory.GetValueOrDefault(entry.Key),
                entry.Key == bestPakCategory))
            .ToList();
    }

    // Le pak répète un talent par palier : un seul est gardé par nom.
    private async Task<List<PalPassiveSkillSyncData>> PassiveSkills(JsonElement? node)
    {
        var result = new List<PalPassiveSkillSyncData>();
        foreach (var passive in node.Items())
        {
            var name = await GetString(passive.Text("name"));
            if (result.All(existing => existing.Name != name)) result.Add(new PalPassiveSkillSyncData(name));
        }

        return result;
    }

    private static List<PalDropSyncData> Drops(JsonElement? node)
    {
        var result = new List<PalDropSyncData>();
        var order = 0;
        foreach (var levelDrop in node.Items())
        {
            var levelLabel = levelDrop.Text("level");
            foreach (var item in levelDrop.Child("items").Items())
            {
                result.Add(new PalDropSyncData(
                    item.Text("itemId"),
                    item.Int("min"),
                    item.Int("max"),
                    item.Decimal("rate"),
                    levelLabel,
                    order++));
            }
        }

        return result;
    }

    private static string? ToSnakeUpper(string? camel)
    {
        if (camel is null) return null;

        var builder = new StringBuilder();
        for (var i = 0; i < camel.Length; i++)
        {
            if (char.IsUpper(camel[i]) && i > 0) builder.Append('_');
            builder.Append(char.ToUpperInvariant(camel[i]));
        }

        return builder.ToString();
    }

    private async Task<string?> GetString(string? stringId)
    {
        if (stringId is null) return null;
        strings ??= await LoadFlatMap("strings.json");
        return strings.GetValueOrDefault(stringId, $"[missing-string:{stringId}]");
    }

    private async Task<string?> GetDescription(string? stringId)
    {
        if (stringId is null) return null;
        descriptions ??= await LoadFlatMap("strings_descriptions.json");
        return descriptions.GetValueOrDefault(stringId, $"[missing-string:{stringId}]");
    }

    // Une table de traduction vide transformerait tous les noms en marqueurs : refusée.
    private async Task<Dictionary<string, string>> LoadFlatMap(string fileName)
    {
        var root = await assetsReader.Read(fileName);
        var map = ((JsonElement?)root).Fields()
            .ToDictionary(field => field.Name, field => PalworldJson.AsText(field.Value) ?? "null");

        return map.Count > 0
            ? map
            : throw AppException.Unavailable(
                "PALWORLD_ASSET_EMPTY",
                $"Le fichier {fileName} ne contient aucune entrée : synchronisation interrompue.");
    }

    // « generatedAt » de version.json : la date de l'extraction, enregistrée avec chaque source.
    private async Task<DateTime> GeneratedAt()
    {
        if (generatedAt is { } cached) return cached;

        var root = await assetsReader.Read("version.json");
        var value = root.Text("generatedAt")
            ?? throw AppException.Unavailable("PALWORLD_ASSET_INVALID", "version.json ne porte pas de generatedAt.");

        generatedAt = DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal).UtcDateTime;
        return generatedAt.Value;
    }
}
