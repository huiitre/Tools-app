namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Recette hors modules de vaisseau. Kind, Target, Name et Grade la désignent à eux quatre.
// Grade : 2 à 5 pour une combinaison ou une arme, 1 à 3 pour une synthèse, null sinon.
public sealed record CraftRecipe(
    string Kind,
    string Target,
    string Name,
    int? Grade,
    List<BlueprintIngredient> Ingredients,
    List<string> Engineers,
    List<BlueprintEffect> Effects)
{
    public bool Matches(CraftWish wish) => (Kind, Target, Name, Grade) == (wish.Kind, wish.Target, wish.Name, wish.Grade);
}

public sealed record CraftWish(string CommanderFid, string Kind, string Target, string Name, int? Grade, int Quantity)
{
    public const int MaxQuantity = 999;

    // Ce qui empêche d'enregistrer la quantité voulue, null si elle est valable ; 0 retire la recette, même disparue des données.
    public string? Problem(IReadOnlyList<CraftRecipe> recipes)
    {
        if (Quantity is < 0 or > MaxQuantity)
        {
            return $"Il faut une quantité entre 0 et {MaxQuantity}.";
        }
        return Quantity == 0 || recipes.Any(recipe => recipe.Matches(this)) ? null : $"Recette inconnue : {Target} / {Name}.";
    }
}
