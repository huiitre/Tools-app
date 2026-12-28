namespace Tools.Api.Modules.EliteDangerous.Commanders.Domain;

// Chaque relevé porte sa date (At) : le plus récent gagne.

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
