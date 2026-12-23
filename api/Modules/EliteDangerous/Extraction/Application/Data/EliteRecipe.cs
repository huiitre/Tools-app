namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

public enum RecipeKind
{
    ShipBlueprint,
    ShipExperimental,
    Synthesis,
    TechnologyBroker,
    EngineerUnlock,
    // Amélioration de grade d'une combinaison ou d'une arme, chez Pioneer Supplies.
    SuitWeaponUpgrade,
    OnFootModification
}

// Target : ce que la recette modifie (« Frame Shift Drive », « Artemis ») ou l'ingénieur débloqué.
// Grade nul pour tout ce qui n'a pas de grade (expérimentaux, déblocages…).
public sealed record EliteRecipe(
    RecipeKind Kind,
    string Target,
    string Name,
    int? Grade,
    IReadOnlyList<string> Engineers,
    IReadOnlyList<RecipeIngredient> Ingredients,
    IReadOnlyList<RecipeEffect> Effects)
{
    // Codes du journal ; vide hors plans et expérimentaux de vaisseau, et dans un fichier publié avant leur ajout.
    public IReadOnlyList<string> JournalCodes { get; init; } = [];
}

public sealed record RecipeIngredient(string Symbol, int Count);

// Effet en texte, tel que publié (« +27% » sur « Damage »).
public sealed record RecipeEffect(string Property, string Value, bool IsGood);
