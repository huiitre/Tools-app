namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// État du commandant utile à l'ingénierie, lu dans le journal. Chaque relevé porte sa date (At) : le plus récent gagne.

// Quantité d'un objet, par son symbole du journal (« carbon »).
public sealed record StockLine(string Symbol, int Count);

// Matériaux du vaisseau : bruts, manufacturés et encodés (la famille vient des données de référence).
public sealed record MaterialStock(List<StockLine> Items, DateTime At);

// Casier du vaisseau (Odyssey) : objets, composants, consommables, données.
public sealed record ShipLockerStock(
    List<StockLine> Items,
    List<StockLine> Components,
    List<StockLine> Consumables,
    List<StockLine> Data,
    DateTime At);

// Soute du vaisseau piloté.
public sealed record CargoStock(List<StockLine> Items, DateTime At);

// Progress : une valeur d'EngineerProgress ; Rank seulement une fois débloqué.
public sealed record EngineerStanding(long EngineerId, string Name, string Progress, int? Rank, int? RankProgress);

// Relation avec un ingénieur, telle que le journal l'écrit.
public static class EngineerProgress
{
    public const string Known = "Known";
    public const string Invited = "Invited";
    public const string Acquainted = "Acquainted";
    public const string Unlocked = "Unlocked";
    public const string Barred = "Barred";
}

public sealed record EngineerStandings(List<EngineerStanding> Engineers, DateTime At);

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

// Ce que Tools vient de lire : un relevé absent ne change rien.
public sealed record EngineeringObservation(
    MaterialStock? Materials,
    ShipLockerStock? ShipLocker,
    CargoStock? Cargo,
    EngineerStandings? Engineers,
    List<CommanderShip> Ships,
    List<SoldShip> SoldShips);

public sealed record CommanderEngineering(
    string CommanderFid,
    string CommanderName,
    MaterialStock? Materials,
    ShipLockerStock? ShipLocker,
    CargoStock? Cargo,
    EngineerStandings? Engineers,
    List<CommanderShip> Ships)
{
    // Tout ce que le commandant possède, par symbole : matériaux, casier Odyssey et soute du vaisseau piloté.
    public Dictionary<string, int> Stock()
    {
        IEnumerable<StockLine> lines =
        [
            .. Materials?.Items ?? [],
            .. ShipLocker?.Items ?? [],
            .. ShipLocker?.Components ?? [],
            .. ShipLocker?.Consumables ?? [],
            .. ShipLocker?.Data ?? [],
            .. Cargo?.Items ?? []
        ];
        return lines.GroupBy(line => line.Symbol).ToDictionary(group => group.Key, group => group.Sum(line => line.Count));
    }

    // Rejouable : l'historique est relu à chaque démarrage de Tools, sur un ou plusieurs postes.
    public CommanderEngineering Observe(EngineeringObservation seen)
    {
        var ships = Ships.ToDictionary(ship => ship.ShipId);
        foreach (var ship in seen.Ships)
        {
            ships[ship.ShipId] = ships.TryGetValue(ship.ShipId, out var known) ? Merge(known, ship) : ship;
        }
        foreach (var sold in seen.SoldShips)
        {
            if (ships.TryGetValue(sold.ShipId, out var known) && sold.At >= known.At)
            {
                ships.Remove(sold.ShipId);
            }
        }

        return this with
        {
            Materials = Newest(Materials, seen.Materials, stock => stock.At),
            ShipLocker = Newest(ShipLocker, seen.ShipLocker, stock => stock.At),
            Cargo = Newest(Cargo, seen.Cargo, stock => stock.At),
            Engineers = Newest(Engineers, seen.Engineers, standings => standings.At),
            Ships = [.. ships.Values.OrderBy(ship => ship.ShipId)]
        };
    }

    private static T? Newest<T>(T? known, T? seen, Func<T, DateTime> at) where T : class =>
        seen is not null && (known is null || at(seen) >= at(known)) ? seen : known;

    // Un hangar plus récent (sans équipement ni immatriculation) ne fait pas oublier ce qui est connu.
    private static CommanderShip Merge(CommanderShip known, CommanderShip seen)
    {
        if (seen.At >= known.At)
        {
            return seen with
            {
                Name = seen.Name ?? known.Name,
                Ident = seen.Ident ?? known.Ident,
                Modules = seen.Modules ?? known.Modules
            };
        }
        return known.Modules is null && seen.Modules is not null ? known with { Modules = seen.Modules } : known;
    }
}
