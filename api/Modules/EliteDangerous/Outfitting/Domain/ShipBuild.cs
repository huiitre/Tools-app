using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Projet de vaisseau enregistré. SourceShipId : vaisseau possédé dont il est la copie, null s'il part d'un vaisseau neuf.
public sealed record ShipBuild(
    long Id,
    string CommanderFid,
    string Name,
    string Ship,
    int? SourceShipId,
    List<BuildModule> Modules,
    DateTime CreatedAt,
    DateTime UpdatedAt)
{
    // Améliorations encore à faire : celles déjà posées sur le vaisseau copié (relevées dans le journal) n'en sont pas.
    // Essais automatiques : seuls les grades voulus comptent, le nombre est calculé à la lecture (RollPlan).
    public List<NewWishlistLine> WishlistLines() =>
        [.. from fitted in Modules
            let engineering = fitted.Engineering
            let target = EngineeringTargets.Of(fitted.Module)
            where engineering is { Modifiers: null } && target is not null && !fitted.Module.Contains('#')
                && (engineering.Experimental is not null || engineering is { Blueprint: not null, Grade: > 0 })
            select new NewWishlistLine(CommanderFid, null, fitted.Slot, fitted.Module, target, engineering.Blueprint,
                [.. Enumerable.Range(1, 5).Select(grade => engineering.Blueprint is not null && grade <= engineering.Grade ? grade : 0)],
                engineering.Experimental) { BuildId = Id }];

    // Emplacements dont l'amélioration à faire a changé depuis l'équipement précédent, et leurs nouvelles lignes de wishlist.
    // Les autres emplacements n'y sont pas : essais réglés à la main et lignes retirées une fois faites restent tels quels.
    public (List<string> Slots, List<NewWishlistLine> Lines) WishlistChanges(IReadOnlyList<BuildModule> previous)
    {
        var slots = Modules.Concat(previous).Select(module => module.Slot).Distinct()
            .Where(slot => Planned(Modules, slot) != Planned(previous, slot)).ToList();
        return (slots, [.. WishlistLines().Where(line => slots.Contains(line.Slot!))]);
    }

    private static (string Module, string? Blueprint, int Grade, string? Experimental)? Planned(IReadOnlyList<BuildModule> modules, string slot) =>
        modules.FirstOrDefault(module => module.Slot == slot) is { Engineering: { Modifiers: null } engineering } fitted
            ? (fitted.Module, engineering.Blueprint, engineering.Grade, engineering.Experimental)
            : null;

    // Équipement lu dans le journal, sans ce qui n'est pas un module (peinture, voix, cockpit).
    public static List<BuildModule> ModulesOf(ShipModel ship, IReadOnlyList<ShipModule> modules, BlueprintIndex blueprints)
    {
        var slots = ship.Slots.Select(slot => slot.Name).ToHashSet();
        return [.. modules.Where(module => slots.Contains(module.Slot))
            .Select(module => new BuildModule(module.Slot, module.Item, EngineeringOf(module, blueprints)))];
    }

    // Une amélioration absente des données garde son code du journal : ses valeurs relevées suffisent à la chiffrer.
    private static BuildEngineering? EngineeringOf(ShipModule module, BlueprintIndex blueprints)
    {
        if (module.Engineering is not { } engineering)
        {
            return null;
        }
        var target = EngineeringTargets.Of(module.Item);
        return new BuildEngineering(
            blueprints.FindByJournalCode(target, engineering.BlueprintName, false)?.Name ?? engineering.BlueprintName,
            engineering.Level,
            blueprints.FindByJournalCode(target, engineering.ExperimentalEffect, true)?.Name ?? engineering.ExperimentalEffect,
            engineering.Modifiers);
    }
}

public sealed record NewShipBuild(string CommanderFid, string Name, string Ship, int? SourceShipId, List<BuildModule> Modules);

// Module d'un emplacement, par sa clé (OutfittingModule.Key).
public sealed record BuildModule(string Slot, string Module, BuildEngineering? Engineering);

// Blueprint, Experimental : noms des recettes. Modifiers : valeurs relevées dans le journal sur un module déjà amélioré,
// qui l'emportent sur les effets du plan ; null pour une amélioration à faire.
public sealed record BuildEngineering(string? Blueprint, int Grade, string? Experimental, List<ModuleModifier>? Modifiers);
