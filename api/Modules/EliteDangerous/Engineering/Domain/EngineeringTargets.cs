namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Type de module des recettes d'ingénierie (recipe.target) d'un module du journal ; null s'il ne s'améliore pas.
// Modules Guardian, AX et utilitaires sans plan (scanner de découverte, ordinateur d'appontage…) : aucun plan d'ingénieur.
public static class EngineeringTargets
{
    private static readonly Dictionary<string, string> ByPrefix = new()
    {
        ["hpt_beamlaser"] = "Beam Laser",
        ["hpt_pulselaserburst"] = "Burst Laser",
        ["hpt_pulselaser"] = "Pulse Laser",
        ["hpt_cannon"] = "Cannon",
        ["hpt_slugshot"] = "Fragment Cannon",
        ["hpt_minelauncher"] = "Mine Launcher",
        ["hpt_basicmissilerack"] = "Missile Rack",
        ["hpt_dumbfiremissilerack"] = "Missile Rack",
        ["hpt_drunkmissilerack"] = "Missile Rack",
        ["hpt_multicannon"] = "Multi-cannon",
        ["hpt_plasmaaccelerator"] = "Plasma Accelerator",
        ["hpt_railgun"] = "Rail Gun",
        ["hpt_advancedtorppylon"] = "Torpedo Pylon",
        ["hpt_cargoscanner"] = "Manifest Scanner",
        ["hpt_chafflauncher"] = "Chaff Launcher",
        ["hpt_cloudscanner"] = "Wake Scanner",
        ["hpt_crimescanner"] = "Kill Warrant Scanner",
        ["hpt_electroniccountermeasure"] = "Electronic Countermeasure",
        ["hpt_heatsinklauncher"] = "Heat Sink Launcher",
        ["hpt_plasmapointdefence"] = "Point Defence",
        ["hpt_shieldbooster"] = "Shield Booster",
        ["int_dronecontrol_collection"] = "Collector Limpet Controller",
        ["int_dronecontrol_fueltransfer"] = "Fuel Transfer Limpet Controller",
        ["int_dronecontrol_prospector"] = "Prospector Limpet Controller",
        ["int_dronecontrol_resourcesiphon"] = "Hatch Breaker Limpet Controller",
        ["int_detailedsurfacescanner"] = "Surface Scanner",
        ["int_fsdinterdictor"] = "Frame Shift Drive Interdictor",
        ["int_fuelscoop"] = "Fuel Scoop",
        ["int_hullreinforcement"] = "Hull Reinforcement Package",
        ["int_refinery"] = "Refinery",
        ["int_repairer"] = "Auto Field-Maintenance Unit",
        ["int_shieldcellbank"] = "Shield Cell Bank",
        ["int_shieldgenerator"] = "Shield Generator",
        ["int_engine"] = "Thrusters",
        ["int_hyperdrive"] = "Frame Shift Drive",
        ["int_lifesupport"] = "Life Support",
        ["int_powerdistributor"] = "Power Distributor",
        ["int_powerplant"] = "Power Plant",
        ["int_sensors"] = "Sensors"
    };

    public static string? Of(string module)
    {
        var symbol = module.ToLowerInvariant();
        if (symbol.Contains("_armour_"))
        {
            return "Armour";
        }
        // Le préfixe s'arrête à un « _ » : « hpt_pulselaser » ne prend pas « hpt_pulselaserburst_… ».
        return ByPrefix.FirstOrDefault(entry => symbol.StartsWith(entry.Key + "_", StringComparison.Ordinal)).Value;
    }
}
