using System.Text.Json;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

// Nature d'une donnée d'équipement ; ModifierAction : effets chiffrés des expérimentaux et attributs visés par les libellés du journal.
public enum OutfittingKind
{
    Shipyard,
    Ship,
    ShipSlots,
    Module,
    Blueprint,
    Special,
    ModifierAction,
    Modification,
    ModuleModifications
}

// Une donnée chiffrée d'équipement (vaisseau, module, plan…), telle que la source la publie, sans rien en retirer.
public sealed record EliteOutfittingEntry(OutfittingKind Kind, string Key, JsonElement Data);
