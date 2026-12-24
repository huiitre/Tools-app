namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Quels modules entrent dans quel emplacement, comme au chantier du jeu.
public static class SlotRules
{
    // Marge que le jeu compte en plus de la coque pour écarter les propulseurs et boucliers trop faibles.
    private const double MassMargin = 6.5;

    private static readonly HashSet<string> SameSizeOnly = ["ls", "s"];

    // Modules réservés aux vaisseaux qui ont le trait indiqué.
    private static readonly Dictionary<string, string> RequiredTraits = new()
    {
        ["pcq"] = "luxuryCabins",
        ["fh"] = "fighterHangars",
        ["fhmkii"] = "vesselHangarsMkII",
        ["lpvmkii"] = "vehicleHangarsMkII"
    };

    // Un seul de chaque par vaisseau ; les trois sortes de générateur de bouclier comptent ensemble.
    private static readonly Dictionary<string, string> UniqueGroups = new()
    {
        ["sg"] = "générateur de bouclier", ["bsg"] = "générateur de bouclier", ["psg"] = "générateur de bouclier",
        ["rf"] = "raffinerie", ["fs"] = "récupérateur de carburant", ["fh"] = "hangar de chasseurs", ["gfsb"] = "survolteur de FSD",
        ["dc"] = "ordinateur d'appontage", ["ews"] = "stabilisateur d'armes expérimentales", ["mlc"] = "contrôleur de drones multiple"
    };

    public static bool Fits(ShipModel ship, ShipSlot slot, OutfittingModule module)
    {
        // Un réservoir se monte aussi dans un emplacement optionnel.
        var kindFits = module.Kind == slot.Kind || (module.Group == "ft" && slot.Kind == SlotKind.Optional);
        if (!kindFits || (module.Ships is not null && !module.Ships.Contains(ship.Id)))
        {
            return false;
        }
        if (slot.Kind == SlotKind.Armour)
        {
            return true;
        }
        if (module.Class > slot.Size || (slot.Kind == SlotKind.Core && MustMatchSize(module) && module.Class != slot.Size))
        {
            return false;
        }
        if (slot.Groups is not null ? !slot.Groups.Contains(module.Group) : module.Group == "crl")
        {
            return false;
        }
        if (RequiredTraits.TryGetValue(module.Group, out var trait) && !ship.Traits.Contains(trait))
        {
            return false;
        }
        if (module.Group == "mvr" && !slot.Volley && ship.Slots.Any(candidate => candidate.Volley))
        {
            return false;
        }
        var maxMass = module.Stat("maxmass");
        return maxMass == 0 || maxMass >= ship.Property("hullMass") + MassMargin;
    }

    // Ce qui empêcherait cet équipement au chantier, en clair.
    public static List<string> Problems(ShipModel ship, IReadOnlyList<(ShipSlot Slot, OutfittingModule Module)> fitted)
    {
        var problems = new List<string>();
        foreach (var slot in ship.Slots.Where(slot => slot.Kind is SlotKind.Core or SlotKind.Armour && fitted.All(entry => entry.Slot != slot)))
        {
            problems.Add($"Module principal manquant : {slot.Name}.");
        }
        foreach (var (slot, module) in fitted.Where(entry => !Fits(ship, entry.Slot, entry.Module)))
        {
            problems.Add($"{module.NameFr ?? module.Name} {module.Class}{module.Rating} n'entre pas dans {slot.Name}.");
        }
        foreach (var group in fitted.Where(entry => UniqueGroups.ContainsKey(entry.Module.Group)).GroupBy(entry => UniqueGroups[entry.Module.Group]))
        {
            if (group.Count() > 1)
            {
                problems.Add($"Un seul par vaisseau : {group.Key}.");
            }
        }
        return problems;
    }

    // Un FSD à surcharge n'existe que dans la taille exacte de son emplacement.
    private static bool MustMatchSize(OutfittingModule module) =>
        SameSizeOnly.Contains(module.Group) || (module.Group == "fsd" && module.Symbol.Contains("_overcharge_"));
}
