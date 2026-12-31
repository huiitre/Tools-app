namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Amélioration voulue : un plan avec ses essais par grade, et/ou un expérimental, pour un module d'un vaisseau ou hors vaisseau.
// Rolls : essais voulus pour les grades 1 à 5, 0 pour un grade non voulu. Sans ManualRolls, seuls les grades voulus comptent (RollPlan).
public sealed record WishlistLine(
    long Id,
    string CommanderFid,
    int? ShipId,
    string? Slot,
    string? Module,
    string Target,
    string? Blueprint,
    List<int> Rolls,
    string? Experimental,
    DateTime CreatedAt)
{
    // Projet d'où vient la ligne, null pour un vaisseau possédé ou une ligne hors vaisseau.
    public long? BuildId { get; init; }

    // Essais réglés à la main ; faux : calculés selon le rang chez l'ingénieur.
    public bool ManualRolls { get; init; }

    public NewWishlistLine ToNew() => new(CommanderFid, ShipId, Slot, Module, Target, Blueprint, Rolls, Experimental)
        { BuildId = BuildId, ManualRolls = ManualRolls };
}

public sealed record NewWishlistLine(
    string CommanderFid,
    int? ShipId,
    string? Slot,
    string? Module,
    string Target,
    string? Blueprint,
    List<int> Rolls,
    string? Experimental)
{
    public const int MaxRolls = 50;

    public long? BuildId { get; init; }

    public bool ManualRolls { get; init; }

    // Ce qui empêche d'ajouter la ligne, null si elle est valable au regard des plans connus.
    public string? Problem(BlueprintIndex blueprints)
    {
        if (Rolls.Count != 5 || Rolls.Any(rolls => rolls is < 0 or > MaxRolls))
        {
            return $"Il faut un nombre d'essais entre 0 et {MaxRolls} pour chacun des 5 grades.";
        }
        if (Blueprint is null && Experimental is null)
        {
            return "Choisir un plan ou un expérimental.";
        }
        if (Module is not null && EngineeringTargets.Of(Module) != Target)
        {
            return $"Le module {Module} ne prend pas les plans « {Target} ».";
        }
        if (Blueprint is null && Rolls.Any(rolls => rolls > 0))
        {
            return "Des essais sans plan.";
        }
        if (Blueprint is not null)
        {
            var known = blueprints.Find(Target, Blueprint, false);
            if (known is null)
            {
                return $"Plan inconnu : {Target} / {Blueprint}.";
            }
            if (Rolls.All(rolls => rolls == 0))
            {
                return "Choisir au moins un grade.";
            }
            var missing = Enumerable.Range(1, 5).Where(grade => Rolls[grade - 1] > 0 && known.Grades.All(entry => entry.Grade != grade)).ToList();
            if (missing.Count > 0)
            {
                return $"Le plan {Blueprint} n'a pas de grade {string.Join(", ", missing)}.";
            }
        }
        if (Experimental is not null && blueprints.Find(Target, Experimental, true) is null)
        {
            return $"Expérimental inconnu : {Target} / {Experimental}.";
        }
        return null;
    }
}
