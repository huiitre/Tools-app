using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Vaisseau équipé, prêt à afficher : chaque emplacement avec son module, la fiche chiffrée et ce qui cloche.
public sealed record BuildSheet(string Ship, List<BuildSlot> Slots, ShipStatistics Statistics, List<string> Problems)
{
    // Un emplacement ou un module inconnu des données est ignoré et signalé.
    public static BuildSheet Of(ShipModel ship, IReadOnlyList<BuildModule> modules, OutfittingReference reference, BlueprintIndex blueprints)
    {
        var problems = new List<string>();
        var bySlot = new Dictionary<string, (OutfittingModule Module, BuildEngineering? Engineering)>();
        foreach (var fitted in modules)
        {
            if (ship.Slots.All(slot => slot.Name != fitted.Slot) || !reference.Modules.TryGetValue(fitted.Module, out var module))
            {
                problems.Add($"Module sans données, non compté : {fitted.Module} ({fitted.Slot}).");
                continue;
            }
            bySlot[fitted.Slot] = (module, fitted.Engineering);
            if (UnknownPlan(module, fitted.Engineering, blueprints) is { } unknown)
            {
                problems.Add($"Amélioration inconnue, non comptée : {unknown} ({fitted.Slot}).");
            }
        }

        var occupied = ship.Slots.Where(slot => bySlot.ContainsKey(slot.Name)).ToList();
        problems.AddRange(SlotRules.Problems(ship, [.. occupied.Select(slot => (slot, bySlot[slot.Name].Module))]));
        var statistics = ShipCalculator.Compute(ship,
            [.. occupied.Select(slot => (slot, EngineeredModule.Of(bySlot[slot.Name].Module, bySlot[slot.Name].Engineering, blueprints, reference.Effects)))]);
        problems.AddRange(StatisticProblems(statistics));

        return new BuildSheet(ship.Symbol,
            [.. ship.Slots.Select(slot => new BuildSlot(slot.Name, CategoryOf(slot.Kind), slot.Size,
                bySlot.TryGetValue(slot.Name, out var fitted) ? FittedModule.Of(fitted.Module, fitted.Engineering) : null))],
            statistics, problems);
    }

    // Plan ou expérimental à faire que les données ne connaissent pas ; null si tout est connu ou déjà posé.
    private static string? UnknownPlan(OutfittingModule module, BuildEngineering? engineering, BlueprintIndex blueprints)
    {
        if (engineering is null || engineering.Modifiers is not null)
        {
            return null;
        }
        if (engineering.Blueprint is not null && blueprints.Find(module.EngineeringTarget, engineering.Blueprint, false) is null)
        {
            return engineering.Blueprint;
        }
        return blueprints.Find(module.EngineeringTarget, engineering.Experimental, true) is null ? engineering.Experimental : null;
    }

    private static IEnumerable<string> StatisticProblems(ShipStatistics statistics)
    {
        if (statistics.Power.Deployed > statistics.Power.Available)
        {
            yield return statistics.Power.Retracted > statistics.Power.Available
                ? "Consommation au-dessus du générateur, armes rentrées : des modules à éteindre."
                : "Consommation au-dessus du générateur, armes sorties.";
        }
        if (statistics.Motion.Speed == 0)
        {
            yield return "Propulseurs trop faibles pour cette masse.";
        }
    }

    // Catégories de la page Ingénierie, celles de FDevIDs.
    private static string CategoryOf(SlotKind kind) => kind switch
    {
        SlotKind.Hardpoint => "hardpoint",
        SlotKind.Utility => "utility",
        SlotKind.Optional => "internal",
        _ => "standard"
    };
}

public sealed record BuildSlot(string Slot, string Category, int Size, FittedModule? Module);

// Target : type de plans d'ingénieur, null si le module ne s'améliore pas ou l'est déjà d'usine.
public sealed record FittedModule(
    string Key, string Item, string Name, string? NameFr, int Class, string Rating, string? Mount, bool PreEngineered, string? Target,
    double Price, double Mass, double Power, BuildEngineering? Engineering)
{
    public static FittedModule Of(OutfittingModule module, BuildEngineering? engineering) => new(
        module.Key, module.Symbol, module.Name, module.NameFr, module.Class, module.Rating, module.Mount, module.PreEngineered is not null,
        module.PreEngineered is null ? module.EngineeringTarget : null,
        module.Stat("cost"), module.Stat("mass"), module.Stat("power"), engineering);
}

// Vaisseau du jeu. Known faux : trop récent, aucune source n'en donne encore les caractéristiques.
public sealed record ShipOffer(string Symbol, string Name, string? Manufacturer, double? Price, bool Known);
