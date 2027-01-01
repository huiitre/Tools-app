namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Ce qui s'achète en station, reconnu par son symbole.
public abstract record SoughtItem(string Symbol);

// Names : ses noms anglais, plusieurs quand une version préconçue porte le même symbole.
public sealed record SoughtModule(string Symbol, IReadOnlyList<string> Names, int Class, string Rating) : SoughtItem(Symbol);

public sealed record SoughtShip(string Symbol, string Name) : SoughtItem(Symbol);

// Station et tous les modules et vaisseaux qu'elle vend, par symbole. Distance en al, DistanceToArrival en secondes-lumière depuis l'étoile.
// Pad : sa plus grande plateforme (L, M ou S), vide si inconnue.
public sealed record OutfittingStation(
    string Name, string System, long SystemId, double Distance, double DistanceToArrival, string Pad, DateTimeOffset? ReadAt, IReadOnlySet<string> Symbols);

// Station à visiter. Modules : symboles qu'elle vend parmi ceux cherchés, vaisseau compris. ReadAt : date du relevé de son équipement.
// NeedsPermit : son système est fermé à qui n'a pas le permis.
public sealed record ModuleSeller(
    string Station, string System, long SystemId, bool NeedsPermit, double Distance, double DistanceToArrival, string Pad, DateTimeOffset? ReadAt,
    IReadOnlyList<string> Modules)
{
    public static ModuleSeller Of(OutfittingStation station, IReadOnlyList<SoughtItem> sought, bool needsPermit) => new(
        station.Name, station.System, station.SystemId, needsPermit, station.Distance, station.DistanceToArrival, station.Pad, station.ReadAt,
        [.. sought.Where(item => station.Symbols.Contains(item.Symbol)).Select(item => item.Symbol)]);

    // Détour accepté, en al, pour s'épargner un arrêt.
    private const double AcceptedDetour = 50;

    // Vrai si other vend tout ce que vend cette station, et davantage, sans être beaucoup plus loin ni demander un permis de plus.
    public bool IsReplacedBy(ModuleSeller other) =>
        other.Modules.Count > Modules.Count && Modules.All(other.Modules.Contains) && other.Distance - Distance <= AcceptedDetour
        && (NeedsPermit || !other.NeedsPermit);
}

// Ambiguous : modules cherchés dont la source ne dit pas si la station vend la version ordinaire ou la préconçue.
public sealed record ModuleSellers(IReadOnlyList<ModuleSeller> Stations, IReadOnlyList<string> Ambiguous);

// Url : recherche ouverte sur le site, déjà remplie.
public sealed record SellerSearchPage(string Url);
