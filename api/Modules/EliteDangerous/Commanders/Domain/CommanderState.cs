namespace Tools.Api.Modules.EliteDangerous.Commanders.Domain;

// Ce que Tools vient de lire : un relevé absent ne change rien.
public sealed record CommanderObservation(
    MaterialStock? Materials,
    ShipLockerStock? ShipLocker,
    CargoStock? Cargo,
    EngineerStandings? Engineers,
    List<CommanderShip> Ships,
    List<SoldShip> SoldShips);

// État d'un commandant, lu dans le journal du jeu : stocks, relations avec les ingénieurs, vaisseaux possédés.
public sealed record CommanderState(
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
    public CommanderState Observe(CommanderObservation seen)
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
