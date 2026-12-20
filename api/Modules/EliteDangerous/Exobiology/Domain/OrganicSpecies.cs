namespace Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

// Espèce telle que le journal la nomme : symboles du jeu ($Codex_Ent_…) et libellés.
public sealed record OrganicSpecies(
    string GenusSymbol,
    string SpeciesSymbol,
    string SpeciesName,
    string VariantSymbol,
    string VariantName);
