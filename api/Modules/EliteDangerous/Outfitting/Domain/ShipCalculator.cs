namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Chiffre un vaisseau équipé. Formules de Coriolis (EDCD, licence MIT), vérifiées contre lui et contre le journal du jeu.
public static class ShipCalculator
{
    private const double CargoHatchPower = 0.6;
    // Secondes avant qu'un bouclier effondré commence à revenir.
    private const double CollapseDelay = 16;
    // FSD Mk II du Caspian : une étoile à neutrons multiplie sa portée par 6 au lieu de 4.
    private const string StrongSupercharge = "overchargebooster_mkii";

    private static readonly HashSet<string> HullReinforcements = ["hr", "ghrp", "mahr"];
    private static readonly HashSet<string> ModuleReinforcements = ["mrp", "gmrp"];

    public static ShipStatistics Compute(ShipModel ship, IReadOnlyList<(ShipSlot Slot, EngineeredModule Module)> fitted)
    {
        var modules = fitted.Select(entry => entry.Module).ToList();
        var mass = Mass(ship, modules);
        var distributor = InGroup(modules, "pd").FirstOrDefault();
        return new ShipStatistics(
            ship.Property("hullCost") + modules.Sum(module => module.Stat("cost")),
            mass,
            Jump(modules, mass),
            Motion(ship, modules, mass, distributor),
            Power(modules),
            Shield(ship, modules, distributor),
            Hull(ship, modules),
            Weapons(fitted, distributor));
    }

    private static MassStatistics Mass(ShipModel ship, List<EngineeredModule> modules)
    {
        var unladen = ship.Property("hullMass") + modules.Sum(module => module.Stat("mass"));
        var fuel = modules.Sum(module => module.Stat("fuel"));
        var cargo = modules.Sum(module => (int)Math.Round(module.Stat("cargo"), MidpointRounding.AwayFromZero));
        return new MassStatistics(ship.Property("hullMass"), unladen, unladen + fuel + cargo, fuel, ship.Property("reserveFuelCapacity"), cargo,
            (int)modules.Sum(module => module.Stat("passengers")));
    }

    private static JumpStatistics Jump(List<EngineeredModule> modules, MassStatistics mass)
    {
        var drive = InGroup(modules, "fsd").FirstOrDefault();
        if (drive is null)
        {
            return new JumpStatistics(0, 0, 0, 0, 0, null);
        }
        var bonus = InGroup(modules, "gfsb").Sum(module => module.Stat("jumpboost"));
        var maxFuel = Math.Min(drive.Stat("maxfuel"), mass.Fuel);

        double Single(double shipMass, double fuel) =>
            Math.Pow(Math.Min(fuel, maxFuel) / drive.Stat("fuelmul"), 1 / drive.Stat("fuelpower")) * drive.Stat("optmass") / (shipMass + mass.ReserveFuel) + bonus;

        double Total(double shipMass)
        {
            var range = 0.0;
            for (var fuel = mass.Fuel; fuel > 0 && maxFuel > 0; fuel -= maxFuel)
            {
                range += Single(shipMass, fuel);
                shipMass -= Math.Min(fuel, maxFuel);
            }
            return range;
        }

        return new JumpStatistics(
            // Le jeu ne compte pas la réserve dans MaxJumpRange.
            Single(mass.Unladen + maxFuel - mass.ReserveFuel, maxFuel),
            Single(mass.Unladen + mass.Fuel, mass.Fuel),
            Single(mass.Laden, mass.Fuel),
            Total(mass.Unladen + mass.Fuel),
            Total(mass.Laden),
            new JumpDrive(drive.Stat("optmass"), drive.Stat("maxfuel"), drive.Stat("fuelmul"), drive.Stat("fuelpower"),
                drive.Module.Symbol.Contains(StrongSupercharge, StringComparison.OrdinalIgnoreCase) ? 6 : 4, bonus));
    }

    // Réservoir plein, soute vide.
    private static MotionStatistics Motion(ShipModel ship, List<EngineeredModule> modules, MassStatistics mass, EngineeredModule? distributor)
    {
        var thrusters = InGroup(modules, "t").FirstOrDefault();
        var moving = mass.Unladen + mass.Fuel + mass.ReserveFuel;
        if (thrusters is null || moving > thrusters.Stat("maxmass"))
        {
            return new MotionStatistics(0, null, 0, 0, 0);
        }
        var speed = MassCurve(thrusters, moving, "speed");
        var rotation = MassCurve(thrusters, moving, "rotation");
        var canBoost = distributor is not null && distributor.Stat("engcap") >= ship.Property("boostEnergy");
        return new MotionStatistics(
            speed * ship.Property("speed"),
            canBoost ? speed * ship.Property("boost") : null,
            rotation * ship.Property("pitch"),
            rotation * ship.Property("roll"),
            rotation * ship.Property("yaw"));
    }

    private static PowerStatistics Power(List<EngineeredModule> modules)
    {
        var always = CargoHatchPower;
        var deployed = 0.0;
        foreach (var module in modules)
        {
            if (module.Module.Kind is SlotKind.Hardpoint or SlotKind.Utility && !module.Module.AlwaysPowered)
            {
                deployed += module.Stat("power");
            }
            else
            {
                always += module.Stat("power");
            }
        }
        return new PowerStatistics(modules.Sum(module => module.Stat("pgen")), always, always + deployed);
    }

    private static ShieldStatistics Shield(ShipModel ship, List<EngineeredModule> modules, EngineeredModule? distributor)
    {
        var cells = InGroup(modules, "scb").Sum(cell => cell.Stat("shieldreinforcement") * cell.Stat("duration") * (cell.Stat("ammo") + 1));
        var generator = modules.FirstOrDefault(module => module.Module.IsShieldGenerator);
        if (generator is null)
        {
            return new ShieldStatistics(0, new ByDamageType(0, 0, 0), new ByDamageType(0, 0, 0), cells, null, null);
        }

        var boosters = InGroup(modules, "sb");
        var strength = ship.Property("baseShieldStrength") * MassCurve(generator, ship.Property("hullMass"), "")
            * (1 + boosters.Sum(booster => booster.Stat("shieldboost")))
            + InGroup(modules, "gsrp").Sum(module => module.Stat("shieldaddition"));

        double Resistance(string type)
        {
            var own = 1 - generator.Stat(type);
            var passing = boosters.Aggregate(own, (damage, booster) => damage * (1 - booster.Stat(type)));
            // Au-delà de 30 % gagnés par les survolteurs, chaque point compte pour moitié.
            var threshold = own * 0.7;
            return 1 - (passing < threshold ? threshold / 2 + passing / 2 : passing);
        }

        var resistances = new ByDamageType(Resistance("kinres"), Resistance("thermres"), Resistance("explres"));
        return new ShieldStatistics(
            strength,
            resistances,
            Effective(strength, resistances),
            cells,
            CollapseDelay + Refill(strength / 2, generator.Stat("brokenregen"), generator, distributor),
            Refill(strength / 2, generator.Stat("regen"), generator, distributor));
    }

    // Le bouclier se remplit à sa vitesse tant que le condensateur suit, puis au rythme de la recharge de celui-ci.
    private static double? Refill(double missing, double rate, EngineeredModule generator, EngineeredModule? distributor)
    {
        if (distributor is null || rate == 0)
        {
            return null;
        }
        var energyPerPoint = generator.Stat("distdraw");
        var drain = rate * energyPerPoint - distributor.Stat("sysrate");
        var sustained = drain <= 0 ? double.PositiveInfinity : distributor.Stat("syscap") / drain;
        return missing <= sustained * rate
            ? missing / rate
            : sustained + (missing - sustained * rate) * energyPerPoint / distributor.Stat("sysrate");
    }

    private static HullStatistics Hull(ShipModel ship, List<EngineeredModule> modules)
    {
        var plating = modules.FirstOrDefault(module => module.Module.Kind == SlotKind.Armour);
        var reinforcements = modules.Where(module => HullReinforcements.Contains(module.Module.Group)).ToList();
        var moduleReinforcements = modules.Where(module => ModuleReinforcements.Contains(module.Module.Group)).ToList();
        var armour = ship.Property("baseArmour") * (1 + (plating?.Stat("hullboost") ?? 0) + reinforcements.Sum(module => module.Stat("hullboost")))
            + reinforcements.Sum(module => module.Stat("hullreinforcement"));

        double Resistance(string type) =>
            StackArmour(plating?.Stat(type) ?? 0, [.. reinforcements.Select(module => module.Stat(type)).Order()]);

        var resistances = new ByDamageType(Resistance("kinres"), Resistance("thermres"), Resistance("explres"));
        return new HullStatistics(
            armour,
            ship.Property("hardness"),
            resistances,
            Resistance("causres"),
            Effective(armour, resistances),
            moduleReinforcements.Sum(module => module.Stat("integrity")),
            1 - moduleReinforcements.Aggregate(1.0, (passing, module) => passing * (1 - module.Stat("protection"))));
    }

    // Renforts du plus faible au plus fort, rendement décroissant au-delà de 30 %, plafond à 75 %.
    private static double StackArmour(double plating, List<double> reinforcements)
    {
        var total = plating;
        foreach (var reinforcement in reinforcements)
        {
            var added = reinforcement > 0.3 ? reinforcement * 2 - 0.3 : reinforcement;
            var stacked = 1 - (1 - total) * (1 - added);
            var floor = Math.Max(0.3, total);
            var reduced = floor + (stacked - floor) / (1 - floor) * (0.65 - floor);
            total = reduced >= 0.3 ? reduced : stacked;
        }
        return Math.Min(0.75, total);
    }

    private static WeaponStatistics Weapons(IReadOnlyList<(ShipSlot Slot, EngineeredModule Module)> fitted, EngineeredModule? distributor)
    {
        var lines = new List<WeaponLine>();
        var byType = new DamageShares(0, 0, 0, 0);
        var sustainedEnergy = 0.0;
        foreach (var (slot, weapon) in fitted.Where(entry => entry.Slot.Kind == SlotKind.Hardpoint && entry.Module.Stat("damage") > 0))
        {
            var rate = RateOfFire(weapon);
            var damage = weapon.Stat("damage") * weapon.Stat("roundspershot", 1) * rate;
            var sustained = damage * SustainedShare(weapon, rate);
            var energy = weapon.Stat("distdraw") * rate;
            lines.Add(new WeaponLine(slot.Name, damage, sustained, weapon.Stat("piercing"), weapon.Stat("range"), weapon.Stat("falloff"),
                energy, weapon.Stat("thermload") * rate));
            sustainedEnergy += energy * SustainedShare(weapon, rate);
            if (weapon.Damage is { } shares)
            {
                byType = new DamageShares(
                    byType.Absolute + sustained * shares.Absolute, byType.Explosive + sustained * shares.Explosive,
                    byType.Kinetic + sustained * shares.Kinetic, byType.Thermal + sustained * shares.Thermal);
            }
        }

        var drain = sustainedEnergy - (distributor?.Stat("weprate") ?? 0);
        return new WeaponStatistics(
            lines.Sum(line => line.Damage), lines.Sum(line => line.SustainedDamage), byType, lines.Sum(line => line.Energy), lines.Sum(line => line.Heat),
            drain > 0 ? (distributor?.Stat("wepcap") ?? 0) / drain : null, lines);
    }

    // Tirs par seconde, rafales et temps de charge compris ; une arme à rayon continu compte pour 1.
    private static double RateOfFire(EngineeredModule weapon)
    {
        var rate = weapon.Stat("rof");
        if (rate == 0)
        {
            return 1;
        }
        var burst = weapon.Stat("burst", 1);
        return burst / ((burst - 1) / weapon.Stat("burstrof", 1) + 1 / rate + weapon.Stat("charge"));
    }

    // Part du temps où l'arme tire vraiment, rechargements compris.
    private static double SustainedShare(EngineeredModule weapon, double rate)
    {
        var clip = Math.Ceiling(Math.Round(weapon.Stat("clip"), 6));
        if (clip == 0)
        {
            return 1;
        }
        if (weapon.AutoLoads)
        {
            clip = clip * 2 - 1;
        }
        var burst = weapon.Stat("burst", 1);
        var cycle = (clip - burst) / rate + (burst - 1) / weapon.Stat("burstrof", 1) + weapon.Stat("reload");
        return cycle > 0 ? clip / cycle / rate : 1;
    }

    // Rendement d'un générateur de bouclier ou de propulseurs selon la masse à porter ; type : courbe propre à la vitesse ou à la rotation.
    private static double MassCurve(EngineeredModule module, double mass, string type)
    {
        double Multiplier(string bound) => module.Stat(bound + type, module.Stat(bound));

        var (minMass, optMass, maxMass) = (module.Stat("minmass"), module.Stat("optmass"), module.Stat("maxmass"));
        var (min, opt, max) = (Multiplier("minmul"), Multiplier("optmul"), Multiplier("maxmul"));
        var share = Math.Min(1, (maxMass - mass) / (maxMass - minMass));
        if (share <= 0)
        {
            return min;
        }
        var exponent = Math.Log((opt - min) / (max - min)) / Math.Log(Math.Min(1, (maxMass - optMass) / (maxMass - minMass)));
        return min + Math.Pow(share, exponent) * (max - min);
    }

    private static ByDamageType Effective(double points, ByDamageType resistances) =>
        new(points / (1 - resistances.Kinetic), points / (1 - resistances.Thermal), points / (1 - resistances.Explosive));

    private static List<EngineeredModule> InGroup(List<EngineeredModule> modules, string group) =>
        [.. modules.Where(module => module.Module.Group == group)];
}
