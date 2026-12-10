namespace Tools.Api.Modules.Dofus.Workshops.Domain;

// Un objet d'atelier avec ses ingrédients et les recettes qui les relient.
public sealed record WorkshopItemContent(
    long Id,
    long ItemId,
    long Quantity,
    IReadOnlyDictionary<long, WorkshopIngredientNode> IngredientsById,
    IReadOnlyDictionary<(long ItemId, long IngredientItemId), long> RecipeQuantities)
{
    public WorkshopQuantities Quantities() => new(ItemId, Quantity, IngredientsById, RecipeQuantities);
}
