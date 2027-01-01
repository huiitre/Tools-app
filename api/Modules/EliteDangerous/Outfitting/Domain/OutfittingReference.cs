using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Tout ce qu'il faut pour équiper un vaisseau et le chiffrer. Vide tant que l'extracteur n'a rien publié.
// Shipyard : nom de chaque vaisseau du jeu par symbole, y compris ceux dont aucune source ne donne encore les caractéristiques.
// ModuleNames : noms anglais de chaque symbole de module, versions préconçues comprises.
public sealed record OutfittingReference(
    IReadOnlyDictionary<string, string> Shipyard,
    IReadOnlyDictionary<string, ShipModel> Ships,
    IReadOnlyDictionary<string, OutfittingModule> Modules,
    IReadOnlyDictionary<string, IReadOnlyList<string>> ModuleNames,
    EngineeringEffects Effects)
{
    public List<ShipOffer> Offers() =>
        [.. Shipyard.Select(entry => Ships.TryGetValue(entry.Key, out var ship)
                ? new ShipOffer(entry.Key, entry.Value, ship.Manufacturer, ship.Price, true)
                : new ShipOffer(entry.Key, entry.Value, null, null, false))
            .OrderBy(offer => offer.Name, StringComparer.Ordinal)];

    // Module ordinaire à chercher en station ; null s'il est inconnu ou préconçu.
    public SoughtModule? Sought(string symbol) =>
        Modules.TryGetValue(symbol, out var module) && module.PreEngineered is null
            ? new SoughtModule(symbol, ModuleNames.GetValueOrDefault(symbol) ?? [module.Name], module.Class, module.Rating)
            : null;

    // Vaisseau à chercher en station ; null s'il est inconnu.
    public SoughtShip? SoughtShip(string symbol) => Shipyard.TryGetValue(symbol, out var name) ? new SoughtShip(symbol, name) : null;
}

// Symbol : nom du vaisseau dans le journal (« type9 »). Id : son nom chez la source, cité par les modules qui lui sont réservés.
// Stock : module d'origine de chaque emplacement occupé. Price : vaisseau neuf avec cet équipement.
public sealed record ShipModel(
    string Symbol,
    string Id,
    string Name,
    string Manufacturer,
    double Price,
    IReadOnlyDictionary<string, double> Properties,
    IReadOnlySet<string> Traits,
    IReadOnlyList<ShipSlot> Slots,
    IReadOnlyDictionary<string, string> Stock)
{
    public double Property(string name) => Properties.GetValueOrDefault(name);
}

public enum SlotKind
{
    Armour,
    Core,
    Hardpoint,
    Utility,
    Optional
}

// Groups : groupes de modules admis, null si l'emplacement prend tout ce qui est de sa taille.
// Volley : seul type d'emplacement de ce vaisseau à prendre le répéteur de minage, quand il en distingue.
public sealed record ShipSlot(string Name, SlotKind Kind, int Size, IReadOnlySet<string>? Groups, bool Volley);

// Key : symbole du module, suivi de « #<id> » pour une version pré-améliorée, qui porte le symbole du module de base.
// Group : type de module de la source (« sg », « fsd »). Ships : seuls vaisseaux qui l'acceptent, null pour tous.
public sealed record OutfittingModule(
    string Key,
    string Symbol,
    string Group,
    SlotKind Kind,
    int Class,
    string Rating,
    string Name,
    string? NameFr,
    string? Mount,
    IReadOnlyDictionary<string, double> Stats,
    DamageShares? Damage,
    IReadOnlySet<string>? Ships,
    bool AlwaysPowered,
    PreEngineering? PreEngineered)
{
    public bool IsShieldGenerator => Group is "sg" or "bsg" or "psg";

    // Type de plans d'ingénieur, null si le module ne s'améliore pas.
    public string? EngineeringTarget => EngineeringTargets.Of(Symbol);

    public double Stat(string name) => Stats.GetValueOrDefault(name);
}

// Part de chaque type dans les dégâts d'une arme (0 à 1).
public sealed record DamageShares(double Absolute, double Explosive, double Kinetic, double Thermal);

// Améliorations d'usine d'un module : des effets donnés un à un, sinon des plans au grade indiqué.
public sealed record PreEngineering(IReadOnlyDictionary<string, double>? Changes, IReadOnlyList<string> Blueprints, int Grade, string? Experimental);
