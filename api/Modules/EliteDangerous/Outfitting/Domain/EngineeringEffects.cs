namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

public enum ChangeMethod
{
    Multiply,
    Add,
    Replace
}

// Changements qu'une amélioration apporte, par attribut ; une fraction (0,2 = +20 %) quand la méthode est Multiply.
public sealed record EffectSet(IReadOnlyDictionary<string, double> Changes, DamageShares? Damage)
{
    public static readonly EffectSet None = new(new Dictionary<string, double>(), null);
}

// Effets chiffrés des plans (grade terminé) et des expérimentaux, par code du journal en minuscules.
// Labels : attribut visé par chaque libellé de modification du journal (« FSDOptimalMass » → « optmass »).
public sealed record EngineeringEffects(
    IReadOnlyDictionary<(string Code, int Grade), EffectSet> Blueprints,
    IReadOnlyDictionary<string, EffectSet> Experimentals,
    IReadOnlyDictionary<string, ChangeMethod> Methods,
    IReadOnlyDictionary<string, string> Labels)
{
    private const string Overcharged = "weapon_overcharged";

    // Le jeu donne le même code au plan « Overcharged » des multicanons et à celui des autres armes, aux effets différents.
    public EffectSet? Blueprint(IEnumerable<string> codes, int grade, string moduleSymbol) =>
        codes.Select(code => code == Overcharged && moduleSymbol.Contains("multicannon") ? "mc_overcharged" : code)
            .Select(code => Blueprints.GetValueOrDefault((code, grade)))
            .FirstOrDefault(effects => effects is not null);

    public EffectSet? Experimental(IEnumerable<string> codes) =>
        codes.Select(code => Experimentals.GetValueOrDefault(code)).FirstOrDefault(effects => effects is not null);
}
