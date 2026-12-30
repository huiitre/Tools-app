namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Module à acheter. Names : ses noms anglais, plusieurs quand une version préconçue porte le même symbole.
public sealed record SoughtModule(string Symbol, IReadOnlyList<string> Names, int Class, string Rating);

// Station et tous les modules qu'elle vend, par symbole. Distance en al, DistanceToArrival en secondes-lumière depuis l'étoile.
// Pad : sa plus grande plateforme (L, M ou S), vide si inconnue.
public sealed record OutfittingStation(
    string Name, string System, double Distance, double DistanceToArrival, string Pad, DateTimeOffset? ReadAt, IReadOnlySet<string> Symbols);

// Station à visiter. Modules : ceux qu'elle vend parmi les modules cherchés. ReadAt : date du relevé de son équipement.
public sealed record ModuleSeller(
    string Station, string System, double Distance, double DistanceToArrival, string Pad, DateTimeOffset? ReadAt, IReadOnlyList<string> Modules)
{
    public static ModuleSeller Of(OutfittingStation station, IReadOnlyList<SoughtModule> sought) => new(
        station.Name, station.System, station.Distance, station.DistanceToArrival, station.Pad, station.ReadAt,
        [.. sought.Where(module => station.Symbols.Contains(module.Symbol)).Select(module => module.Symbol)]);

    // Détour accepté, en al, pour s'épargner un arrêt.
    private const double AcceptedDetour = 50;

    // Vrai si other vend tout ce que vend cette station, et davantage, sans être beaucoup plus loin.
    public bool IsReplacedBy(ModuleSeller other) =>
        other.Modules.Count > Modules.Count && Modules.All(other.Modules.Contains) && other.Distance - Distance <= AcceptedDetour;
}

// Ambiguous : modules cherchés dont la source ne dit pas si la station vend la version ordinaire ou la préconçue.
public sealed record ModuleSellers(IReadOnlyList<ModuleSeller> Stations, IReadOnlyList<string> Ambiguous);
