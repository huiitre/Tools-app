using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdEngineer;

// Convertit blueprints.json et entryData.json d'EDEngineer au format commun. Les recettes y citent leurs
// ingrédients par nom anglais : entryData.json donne le symbole correspondant (FormattedName).
public static class EdEngineerReader
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static (List<EliteItem> Items, List<EliteRecipe> Recipes, List<string> Warnings) Read(
        byte[] entryDataJson,
        byte[] blueprintsJson)
    {
        var entries = JsonSerializer.Deserialize<List<EdEngineerEntryJson>>(WithoutBom(entryDataJson), Json)
            ?? throw new FormatException("entryData.json vide.");
        var blueprints = JsonSerializer.Deserialize<List<EdEngineerBlueprintJson>>(WithoutBom(blueprintsJson), Json)
            ?? throw new FormatException("blueprints.json vide.");

        var warnings = new List<string>();
        var symbolsByName = new Dictionary<string, string>();
        foreach (var entry in entries)
        {
            var symbol = entry.FormattedName.ToLowerInvariant();
            if (symbolsByName.TryGetValue(entry.Name, out var existing))
            {
                if (existing != symbol)
                {
                    warnings.Add($"EDEngineer : « {entry.Name} » désigne {existing} et {symbol}, {existing} retenu dans les recettes.");
                }
                continue;
            }
            symbolsByName[entry.Name] = symbol;
        }

        var items = entries
            .DistinctBy(entry => entry.FormattedName.ToLowerInvariant())
            .Select(ToItem)
            .ToList();

        var recipes = new List<EliteRecipe>();
        foreach (var blueprint in blueprints)
        {
            var ingredients = new List<RecipeIngredient>();
            foreach (var ingredient in blueprint.Ingredients)
            {
                if (symbolsByName.TryGetValue(ingredient.Name, out var symbol))
                {
                    ingredients.Add(new RecipeIngredient(symbol, ingredient.Size));
                }
                else
                {
                    warnings.Add($"EDEngineer : ingrédient inconnu « {ingredient.Name} » dans {blueprint.Type} / {blueprint.Name}.");
                }
            }

            recipes.Add(new EliteRecipe(
                KindOf(blueprint),
                blueprint.Type == "Unlock" ? blueprint.Name : blueprint.Type,
                blueprint.Name,
                blueprint.Grade,
                [.. blueprint.Engineers.Where(engineer => !engineer.StartsWith('@'))],
                ingredients,
                [.. (blueprint.Effects ?? []).Select(effect => new RecipeEffect(effect.Property, effect.Effect, effect.IsGood))]));
        }

        return (items, recipes, warnings);
    }

    // Les fichiers d'EDEngineer commencent par une marque d'ordre UTF-8, refusée par le lecteur JSON.
    private static ReadOnlySpan<byte> WithoutBom(byte[] json) =>
        json.AsSpan().StartsWith("\uFEFF"u8) ? json.AsSpan(3) : json;

    // Les marqueurs « @… » d'EDEngineer désignent qui fabrique : synthèse, courtier, Pioneer Supplies, barman.
    private static RecipeKind KindOf(EdEngineerBlueprintJson blueprint)
    {
        if (blueprint.Type == "Unlock")
        {
            return RecipeKind.EngineerUnlock;
        }
        if (blueprint.Engineers.Contains("@Synthesis"))
        {
            return RecipeKind.Synthesis;
        }
        if (blueprint.Engineers.Contains("@Technology"))
        {
            return RecipeKind.TechnologyBroker;
        }
        if (blueprint.Engineers.Contains("@Merchant"))
        {
            return RecipeKind.SuitWeaponUpgrade;
        }
        if (blueprint.Type is "Suit" or "Weapon")
        {
            return RecipeKind.OnFootModification;
        }
        return blueprint.Grade is null ? RecipeKind.ShipExperimental : RecipeKind.ShipBlueprint;
    }

    private static EliteItem ToItem(EdEngineerEntryJson entry) => new(
        entry.FormattedName.ToLowerInvariant(),
        entry.Kind switch
        {
            "Material" when entry.Subkind == "Raw" => ItemFamily.RawMaterial,
            "Material" => ItemFamily.ManufacturedMaterial,
            "Data" => ItemFamily.EncodedMaterial,
            "Commodity" => ItemFamily.Commodity,
            "OdysseyIngredient" => ItemFamily.MicroResource,
            _ => throw new FormatException($"entryData.json : genre inconnu {entry.Kind} ({entry.Name}).")
        },
        entry.Name,
        entry.Group,
        entry.Rarity switch
        {
            "VeryCommon" => 1,
            "Common" => 2,
            "Standard" => 3,
            "Rare" => 4,
            "VeryRare" => 5,
            _ => null
        },
        null,
        entry.OriginDetails);
}
