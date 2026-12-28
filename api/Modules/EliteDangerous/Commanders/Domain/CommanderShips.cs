namespace Tools.Api.Modules.EliteDangerous.Commanders.Domain;

public sealed record ModuleModifier(string Label, double Value, double OriginalValue, bool LessIsGood);

// Amélioration posée sur un module (Loadout) : blueprint, grade (Level), avancement du grade (Quality, 0 à 1).
public sealed record ModuleEngineering(
    long? BlueprintId,
    string BlueprintName,
    int Level,
    double Quality,
    string? Engineer,
    long? EngineerId,
    string? ExperimentalEffect,
    List<ModuleModifier> Modifiers);

public sealed record ShipModule(string Slot, string Item, ModuleEngineering? Engineering);

// Modules absents (null) : vaisseau seulement vu dans un hangar (StoredShips), jamais piloté depuis le début du journal.
public sealed record CommanderShip(int ShipId, string Type, string? Name, string? Ident, List<ShipModule>? Modules, DateTime At);

public sealed record SoldShip(int ShipId, DateTime At);
