namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

// Codes du journal d'un plan ou d'un expérimental de vaisseau (Loadout : BlueprintName, ExperimentalEffect, en minuscules).
// Plusieurs codes quand le jeu en a changé ; un même code sert à plusieurs modules (« weapon_lightweight »).
public sealed record EliteRecipeCodes(string Target, string Name, IReadOnlyList<string> Codes);
