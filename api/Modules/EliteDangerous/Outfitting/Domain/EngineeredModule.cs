using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Module tel qu'il se comporte une fois amélioré. Formules de Coriolis (EDCD), vérifiées contre lui et contre le journal.
public sealed class EngineeredModule
{
    private static readonly HashSet<string> Resistances = ["explres", "kinres", "thermres", "causres"];

    private readonly Dictionary<string, double> stats;

    public OutfittingModule Module { get; }
    public DamageShares? Damage { get; }

    // Rechargement automatique : une munition rendue tous les deux tirs.
    public bool AutoLoads { get; }

    private EngineeredModule(OutfittingModule module, Dictionary<string, double> stats, DamageShares? damage, bool autoLoads)
    {
        Module = module;
        this.stats = stats;
        Damage = damage;
        AutoLoads = autoLoads;
    }

    public double Stat(string name) => stats.GetValueOrDefault(name);

    public double Stat(string name, double missing) => stats.TryGetValue(name, out var value) && value != 0 ? value : missing;

    public static EngineeredModule Of(
        OutfittingModule module, BuildEngineering? engineering, BlueprintIndex blueprints, EngineeringEffects effects)
    {
        var experimentalCodes = module.PreEngineered is { } factory
            ? (factory.Experimental is null ? [] : [factory.Experimental])
            : blueprints.Find(module.EngineeringTarget, engineering?.Experimental, true)?.JournalCodes ?? [];
        var experimental = effects.Experimental(experimentalCodes) ?? EffectSet.None;
        var autoLoads = experimentalCodes.Contains("special_auto_loader");

        if (engineering?.Modifiers is { } measured)
        {
            return new EngineeredModule(module, Measured(module, measured, effects), experimental.Damage ?? module.Damage, autoLoads);
        }

        var plan = module.PreEngineered is { } preEngineered
            ? FactoryEffects(preEngineered, module, effects)
            : effects.Blueprint(blueprints.Find(module.EngineeringTarget, engineering?.Blueprint, false)?.JournalCodes ?? [], engineering?.Grade ?? 0, module.Symbol)
              ?? EffectSet.None;
        return new EngineeredModule(module, Planned(module, plan, experimental, effects), experimental.Damage ?? plan.Damage ?? module.Damage, autoLoads);
    }

    private static EffectSet FactoryEffects(PreEngineering factory, OutfittingModule module, EngineeringEffects effects)
    {
        if (factory.Changes is not null)
        {
            return new EffectSet(factory.Changes, null);
        }
        var sets = factory.Blueprints.Select(code => effects.Blueprint([code], factory.Grade, module.Symbol) ?? EffectSet.None).ToList();
        return new EffectSet(
            sets.SelectMany(set => set.Changes).GroupBy(change => change.Key).ToDictionary(group => group.Key, group => group.Sum(change => change.Value)),
            sets.Select(set => set.Damage).FirstOrDefault(damage => damage is not null));
    }

    private static Dictionary<string, double> Planned(OutfittingModule module, EffectSet plan, EffectSet experimental, EngineeringEffects effects)
    {
        var stats = BaseStats(module);
        foreach (var attribute in plan.Changes.Keys.Union(experimental.Changes.Keys))
        {
            var known = stats.TryGetValue(attribute, out var value);
            var change = plan.Changes.GetValueOrDefault(attribute);
            var extra = experimental.Changes.GetValueOrDefault(attribute);
            switch (effects.Methods.GetValueOrDefault(attribute))
            {
                // Une résistance ajoutée ne porte que sur les dégâts qui passent encore ; l'expérimental la donne en pour cent.
                case ChangeMethod.Add when Resistances.Contains(attribute):
                    var planned = value + change * (1 - value);
                    stats[attribute] = planned + extra / 100 * (1 - planned);
                    break;
                case ChangeMethod.Add:
                    stats[attribute] = value + change + extra;
                    break;
                case ChangeMethod.Replace:
                    stats[attribute] = extra != 0 ? extra : change;
                    break;
                default:
                    var factor = (1 + change) * (1 + extra);
                    if (attribute is "shieldboost" or "hullboost")
                    {
                        stats[attribute] = (1 + value) * factor - 1;
                    }
                    else if (known)
                    {
                        // Le plan change l'intervalle entre deux tirs, la cadence en est l'inverse.
                        Scale(module, stats, attribute, attribute == "rof" ? 1 / factor : factor);
                    }
                    break;
            }
        }
        return WithFalloff(stats);
    }

    // Valeurs relevées dans le journal : exactes, quels que soient le plan et l'avancement du grade.
    private static Dictionary<string, double> Measured(OutfittingModule module, List<ModuleModifier> modifiers, EngineeringEffects effects)
    {
        var stats = BaseStats(module);
        foreach (var modifier in modifiers)
        {
            if (!effects.Labels.TryGetValue(modifier.Label, out var attribute))
            {
                continue;
            }
            if (attribute == "fallofffromrange")
            {
                stats["falloff"] = modifier.Value;
            }
            else if (Resistances.Contains(attribute) || attribute is "shieldboost" or "hullboost")
            {
                stats[attribute] = modifier.Value / 100;
            }
            else if (effects.Methods.GetValueOrDefault(attribute) != ChangeMethod.Multiply)
            {
                stats[attribute] = modifier.Value;
            }
            else if (modifier.OriginalValue != 0 && stats.ContainsKey(attribute))
            {
                Scale(module, stats, attribute, modifier.Value / modifier.OriginalValue);
            }
        }
        return WithFalloff(stats);
    }

    // La cadence de base vient de l'intervalle entre deux tirs.
    private static Dictionary<string, double> BaseStats(OutfittingModule module)
    {
        var stats = new Dictionary<string, double>(module.Stats);
        if (module.Stat("fireint") > 0)
        {
            stats["rof"] = 1 / module.Stat("fireint");
        }
        return stats;
    }

    private static void Scale(OutfittingModule module, Dictionary<string, double> stats, string attribute, double factor)
    {
        // La masse et le rendement optimaux entraînent toute leur courbe ; un bouclier allégé garde sa masse maximale.
        var scaled = attribute switch
        {
            "optmass" when module.IsShieldGenerator && factor < 1 => ["minmass", "optmass"],
            "optmass" => ["minmass", "optmass", "maxmass"],
            "optmul" => stats.Keys.Where(key => key.StartsWith("minmul") || key.StartsWith("optmul") || key.StartsWith("maxmul")).ToList(),
            _ => new List<string> { attribute }
        };
        foreach (var name in scaled.Where(stats.ContainsKey))
        {
            stats[name] *= factor;
        }
    }

    // Les dégâts ne commencent jamais à baisser au-delà de la portée ; certains plans amènent ce point à la portée même.
    private static Dictionary<string, double> WithFalloff(Dictionary<string, double> stats)
    {
        if (stats.TryGetValue("range", out var range) && (stats.ContainsKey("fallofffromrange") || stats.GetValueOrDefault("falloff") > range))
        {
            stats["falloff"] = range;
        }
        return stats;
    }
}
