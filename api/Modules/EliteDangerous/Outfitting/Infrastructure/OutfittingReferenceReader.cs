using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure;

public sealed record OutfittingRow(string Kind, string Key, string Data);

public sealed record ModuleNameRow(long FdevId, string Symbol, string Name, string? NameFr, string? Mount);

// Traduit les données brutes de Coriolis et de FDevIDs dans le langage du domaine.
public static class OutfittingReferenceReader
{
    private const string LabelPrefix = "outfittingfieldtype_";
    private const string LandingSuite = "PlanetaryApproachSuite";
    private static readonly string[] CoreGroups = ["pp", "t", "fsd", "ls", "pd", "s", "ft"];
    private static readonly string[] CoreSlots =
        ["PowerPlant", "MainEngines", "FrameShiftDrive", "LifeSupport", "PowerDistributor", "Radar", "FuelTank"];

    public static OutfittingReference Read(IReadOnlyList<OutfittingRow> rows, IReadOnlyList<ModuleNameRow> names)
    {
        var data = rows.ToLookup(row => row.Kind, row => (row.Key, Data: JsonSerializer.Deserialize<JsonElement>(row.Data)));
        var nameById = names.ToDictionary(name => name.FdevId);
        // Un symbole peut avoir plusieurs versions ; la plus ancienne est celle de base.
        var nameBySymbol = names.GroupBy(name => name.Symbol).ToDictionary(group => group.Key, group => group.MinBy(name => name.FdevId)!);
        var moduleNames = names.GroupBy(name => name.Symbol)
            .ToDictionary(group => group.Key, IReadOnlyList<string> (group) => [.. group.Select(name => name.Name).Distinct()]);

        var modules = new Dictionary<string, OutfittingModule>();
        var keyById = new Dictionary<(string Category, string Id), OutfittingModule>();
        foreach (var (path, element) in data["MODULE"].OrderBy(entry => entry.Key.StartsWith("internal/ft/")).ThenBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var parts = path.Split('/');
            // Modules de remplissage de Coriolis pour les imports inconnus.
            if (Text(element, "symbol") is not { } symbol || symbol.Contains("_Missing_"))
            {
                continue;
            }
            var module = ToModule(element, parts[0], parts[1], symbol.ToLowerInvariant(), nameBySymbol);
            modules.TryAdd(module.Key, module);
            keyById[(parts[0], parts[2])] = modules[module.Key];
        }

        var shipyard = data["SHIPYARD"].ToDictionary(entry => entry.Key, entry => (Name: Text(entry.Data, "name")!, FdevId: entry.Data.GetProperty("fdevId").GetInt64()));
        var slots = data["SHIP_SLOTS"].Where(entry => entry.Data.TryGetProperty("slots", out _)).ToDictionary(entry => entry.Key, entry => entry.Data.GetProperty("slots"));
        var ships = new Dictionary<string, ShipModel>();
        foreach (var (id, element) in data["SHIP"])
        {
            var name = Text(element.GetProperty("properties"), "name")!;
            var symbol = shipyard.FirstOrDefault(entry => entry.Value.FdevId == Number(element, "edID")).Key
                ?? shipyard.FirstOrDefault(entry => entry.Value.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Key;
            if (symbol is null || !(slots.TryGetValue(symbol, out var slotNames) || slots.TryGetValue(id, out slotNames)))
            {
                continue;
            }
            var armours = AddArmours(element, id, nameById, modules);
            ships[symbol] = ToShip(symbol, id, name, element, slotNames, armours, modules, keyById);
        }

        return new OutfittingReference(shipyard.ToDictionary(entry => entry.Key, entry => entry.Value.Name), ships, modules, moduleNames, ReadEffects(data));
    }

    private static OutfittingModule ToModule(
        JsonElement element, string category, string group, string symbol, Dictionary<string, ModuleNameRow> names)
    {
        var factory = element.TryGetProperty("preEngineered", out var pre) ? ToPreEngineering(pre) : null;
        var name = names.GetValueOrDefault(symbol);
        var size = (int)Number(element, "class");
        return new OutfittingModule(
            factory is null ? symbol : $"{symbol}#{Text(element, "id")}",
            symbol,
            group,
            category switch
            {
                "standard" => SlotKind.Core,
                "hardpoints" => size == 0 ? SlotKind.Utility : SlotKind.Hardpoint,
                _ => SlotKind.Optional
            },
            size,
            Text(element, "rating") ?? "",
            (factory is null ? name?.Name : null) ?? Text(element, "name") ?? Text(element, "ukName") ?? symbol,
            factory is null ? name?.NameFr : null,
            name?.Mount,
            Numbers(element),
            element.TryGetProperty("damagedist", out var damage) ? ToShares(damage) : null,
            ShipsOf(element),
            Number(element, "passive") == 1,
            factory);
    }

    private static IReadOnlySet<string>? ShipsOf(JsonElement module)
    {
        if (!module.TryGetProperty("ship", out var ship) || ship.ValueKind == JsonValueKind.Null)
        {
            return null;
        }
        return ship.ValueKind == JsonValueKind.Array
            ? ship.EnumerateArray().Select(entry => entry.GetString()!).ToHashSet()
            : new HashSet<string> { ship.GetString()! };
    }

    private static PreEngineering ToPreEngineering(JsonElement element) => new(
        element.TryGetProperty("modifiers", out var modifiers) ? Numbers(modifiers) : null,
        [.. element.GetProperty("blueprints").EnumerateArray().Select(code => code.GetString()!.ToLowerInvariant())],
        (int)Number(element, "grade"),
        element.TryGetProperty("experimentalEffects", out var effects)
            ? effects.EnumerateArray().Select(code => code.GetString()!.ToLowerInvariant()).FirstOrDefault()
            : null);

    // Blindages d'un vaisseau, sous leur symbole du journal ; le premier est celui d'origine.
    private static List<OutfittingModule> AddArmours(
        JsonElement ship, string id, Dictionary<long, ModuleNameRow> names, Dictionary<string, OutfittingModule> modules)
    {
        var armours = new List<OutfittingModule>();
        foreach (var element in ship.GetProperty("bulkheads").EnumerateArray())
        {
            if (!names.TryGetValue((long)Number(element, "edID"), out var name))
            {
                continue;
            }
            var armour = new OutfittingModule(name.Symbol, name.Symbol, "bh", SlotKind.Armour, 1, "I", name.Name, name.NameFr, null,
                Numbers(element), null, new HashSet<string> { id }, false, null);
            modules[armour.Key] = armour;
            armours.Add(armour);
        }
        return armours;
    }

    private static ShipModel ToShip(
        string symbol, string id, string name, JsonElement element, JsonElement slotNames, List<OutfittingModule> armours,
        Dictionary<string, OutfittingModule> modules, Dictionary<(string, string), OutfittingModule> keyById)
    {
        var properties = element.GetProperty("properties");
        var sizes = element.GetProperty("slots");
        var defaults = element.GetProperty("defaults");
        var slots = new List<ShipSlot> { new("Armour", SlotKind.Armour, 1, null, false) };
        var stock = new Dictionary<string, string>();
        if (armours.Count > 0)
        {
            stock["Armour"] = armours[0].Key;
        }

        var core = sizes.GetProperty("standard").EnumerateArray().Select(size => size.GetInt32()).ToList();
        var coreStock = defaults.GetProperty("standard").EnumerateArray().Select(entry => entry.ToString()).ToList();
        for (var index = 0; index < core.Count; index++)
        {
            slots.Add(new ShipSlot(CoreSlots[index], SlotKind.Core, core[index], new HashSet<string> { CoreGroups[index] }, false));
            if (CoreModule(CoreGroups[index], coreStock[index], modules, keyById) is { } module)
            {
                stock[CoreSlots[index]] = module.Key;
            }
        }

        foreach (var category in new[] { "hardpoints", "internal" })
        {
            var described = sizes.GetProperty(category).EnumerateArray().ToList();
            var named = slotNames.GetProperty(category).EnumerateArray().ToList();
            var initial = defaults.GetProperty(category).EnumerateArray().Select(entry => entry.ToString()).ToList();
            for (var index = 0; index < Math.Min(described.Count, named.Count); index++)
            {
                var slotName = Text(named[index], "name")!;
                if (slotName == LandingSuite)
                {
                    continue;
                }
                var size = described[index].ValueKind == JsonValueKind.Number ? described[index].GetInt32() : (int)Number(described[index], "class");
                var kind = category == "internal" ? SlotKind.Optional : size == 0 ? SlotKind.Utility : SlotKind.Hardpoint;
                var groups = Eligible(described[index]) ?? Eligible(named[index]);
                slots.Add(new ShipSlot(slotName, kind, size, groups, groups?.Contains("mvr") == true || IsVolley(described[index])));
                // « 0 » : emplacement livré vide.
                if (index < initial.Count && initial[index] != "0" && keyById.TryGetValue((category, initial[index]), out var module))
                {
                    stock[slotName] = module.Key;
                }
            }
        }

        return new ShipModel(symbol, id, name, Text(properties, "manufacturer") ?? "", Number(element, "retailCost"), Numbers(properties),
            properties.EnumerateObject().Where(property => property.Value.ValueKind == JsonValueKind.True).Select(property => property.Name).ToHashSet(),
            slots, stock);
    }

    // Module principal d'origine : son identifiant, sinon sa taille et sa note (« 6E »), le modèle ordinaire avant ses variantes.
    private static OutfittingModule? CoreModule(
        string group, string reference, Dictionary<string, OutfittingModule> modules, Dictionary<(string, string), OutfittingModule> keyById) =>
        keyById.TryGetValue(("standard", reference), out var module) && module.Group == group
            ? module
            : modules.Values.Where(candidate => candidate.Group == group && candidate.PreEngineered is null
                    && $"{candidate.Class}{candidate.Rating}" == reference)
                .OrderBy(candidate => candidate.Symbol.Length).ThenBy(candidate => candidate.Symbol, StringComparer.Ordinal).FirstOrDefault();

    private static IReadOnlySet<string>? Eligible(JsonElement slot) =>
        slot.ValueKind == JsonValueKind.Object && slot.TryGetProperty("eligible", out var eligible)
            ? eligible.EnumerateObject().Select(group => group.Name).ToHashSet()
            : null;

    private static bool IsVolley(JsonElement slot) => slot.ValueKind == JsonValueKind.Object && slot.TryGetProperty("mvr", out _);

    private static EngineeringEffects ReadEffects(ILookup<string, (string Key, JsonElement Data)> data)
    {
        var modifications = data["MODIFICATION"].ToDictionary(entry => entry.Key, entry => entry.Data);
        var blueprints = new Dictionary<(string, int), EffectSet>();
        foreach (var (code, element) in data["BLUEPRINT"])
        {
            foreach (var grade in element.GetProperty("grades").EnumerateObject())
            {
                blueprints[(code.ToLowerInvariant(), int.Parse(grade.Name))] = ToFinishedGrade(grade.Value.GetProperty("features"), modifications);
            }
        }

        var experimentals = new Dictionary<string, EffectSet>();
        var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (code, element) in data["MODIFIER_ACTION"])
        {
            var key = code.ToLowerInvariant();
            if (key.StartsWith(LabelPrefix, StringComparison.Ordinal))
            {
                labels[key[LabelPrefix.Length..]] = element.EnumerateObject().First().Name;
            }
            else
            {
                experimentals[key] = new EffectSet(Numbers(element), element.TryGetProperty("damagedist", out var damage) ? ToShares(damage) : null);
            }
        }

        return new EngineeringEffects(
            blueprints,
            experimentals,
            modifications.ToDictionary(entry => entry.Key, entry => Text(entry.Value, "method") switch
            {
                "additive" => ChangeMethod.Add,
                "overwrite" => ChangeMethod.Replace,
                _ => ChangeMethod.Multiply
            }),
            labels);
    }

    // Chaque effet est donné entre deux bornes : un grade terminé atteint la meilleure.
    private static EffectSet ToFinishedGrade(JsonElement features, Dictionary<string, JsonElement> modifications)
    {
        var changes = new Dictionary<string, double>();
        DamageShares? damage = null;
        foreach (var feature in features.EnumerateObject())
        {
            if (feature.Value.ValueKind == JsonValueKind.Object)
            {
                damage = ToShares(feature.Value);
                continue;
            }
            var bounds = feature.Value.EnumerateArray().Select(bound => bound.GetDouble()).ToList();
            var higherIsBetter = modifications.TryGetValue(feature.Name, out var modification)
                && modification.TryGetProperty("higherbetter", out var higher) && higher.ValueKind == JsonValueKind.True;
            changes[feature.Name] = higherIsBetter ? bounds.Max() : bounds.Min();
        }
        return new EffectSet(changes, damage);
    }

    private static DamageShares ToShares(JsonElement element) =>
        new(Number(element, "A"), Number(element, "E"), Number(element, "K"), Number(element, "T"));

    private static Dictionary<string, double> Numbers(JsonElement element) =>
        element.EnumerateObject().Where(property => property.Value.ValueKind == JsonValueKind.Number)
            .ToDictionary(property => property.Name, property => property.Value.GetDouble());

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
