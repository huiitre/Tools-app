namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

public enum ItemFamily
{
    RawMaterial,
    ManufacturedMaterial,
    EncodedMaterial,
    Commodity,
    RareCommodity,
    // Odyssey : composants, données, objets et consommables récupérés à pied.
    MicroResource
}

// Un objet du jeu, identifié par son symbole du journal en minuscules (Materials.Raw[].Name : « carbon »).
// Grade : 1 (très commun) à 5 (très rare). Origins : où le trouver, en texte libre.
public sealed record EliteItem(
    string Symbol,
    ItemFamily Family,
    string Name,
    string? Category,
    int? Grade,
    long? FdevId,
    IReadOnlyList<string> Origins);
