using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Vaisseaux du commandant prêts à planifier : chaque module avec son nom, son type de plans et son amélioration actuelle.
public sealed record EngineeringFleet(string CommanderFid, string CommanderName, EngineerStandings? Engineers, List<FleetShip> Ships)
{
    public static EngineeringFleet Of(CommanderState state, IReadOnlyDictionary<string, ModuleInfo> modules, BlueprintIndex blueprints)
    {
        FleetModule ToModule(ShipModule module)
        {
            var info = modules.GetValueOrDefault(module.Item);
            var target = EngineeringTargets.Of(module.Item);
            return new FleetModule(module.Slot, module.Item, info?.Name, info?.NameFr, info?.Category, info?.Class, info?.Rating, info?.Mount, target,
                module.Engineering,
                blueprints.FindByJournalCode(target, module.Engineering?.BlueprintName, false)?.Name,
                blueprints.FindByJournalCode(target, module.Engineering?.ExperimentalEffect, true)?.Name);
        }

        return new EngineeringFleet(state.CommanderFid, state.CommanderName, state.Engineers,
            [.. state.Ships.Select(ship => new FleetShip(ship.ShipId, ship.Type, ship.Name, ship.Ident, ship.At,
                ship.Modules?.Select(ToModule).ToList()))]);
    }
}

// Modules null : vaisseau seulement vu au hangar, équipement inconnu.
public sealed record FleetShip(int ShipId, string Type, string? Name, string? Ident, DateTime At, List<FleetModule>? Modules);

// Blueprint, Experimental : noms des recettes de l'amélioration actuelle, null si elle est inconnue des données de référence.
public sealed record FleetModule(
    string Slot,
    string Item,
    string? Name,
    string? NameFr,
    string? Category,
    int? Class,
    string? Rating,
    string? Mount,
    string? Target,
    ModuleEngineering? Engineering,
    string? Blueprint,
    string? Experimental);

public sealed record ModuleInfo(string Symbol, string Name, string? NameFr, string Category, int? Class, string? Rating, string? Mount);
