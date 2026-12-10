namespace Tools.Api.Modules.Dofus.Workshops.Domain;

// Un ingrédient d'un objet d'atelier ; ParentIngredientId null = ingrédient direct de l'objet.
public sealed record WorkshopIngredientNode(long Id, long ItemId, long? ParentIngredientId);

// Quantités à réunir pour un objet d'atelier fabriqué Quantity fois, sous-crafts compris.
public sealed class WorkshopQuantities(
    long mainItemId,
    long mainQuantity,
    IReadOnlyDictionary<long, WorkshopIngredientNode> ingredientsById,
    IReadOnlyDictionary<(long ItemId, long IngredientItemId), long> recipeQuantities)
{
    // Quantité de l'ingrédient pour un seul craft de son parent ; 0 s'il n'est plus dans la recette.
    public long PerCraft(WorkshopIngredientNode ingredient) =>
        recipeQuantities.GetValueOrDefault((ParentItemId(ingredient), ingredient.ItemId), 0);

    // Quantité totale : par craft, multipliée par le nombre de crafts de chaque parent jusqu'à l'objet.
    public long Required(WorkshopIngredientNode ingredient) => PerCraft(ingredient) * CraftCount(ingredient);

    // Nombre de crafts du parent de l'ingrédient ; un parent absent de sa recette compte pour 1 par craft.
    private long CraftCount(WorkshopIngredientNode ingredient)
    {
        if (ingredient.ParentIngredientId is null) return mainQuantity;

        var parent = ingredientsById[ingredient.ParentIngredientId.Value];
        return recipeQuantities.GetValueOrDefault((ParentItemId(parent), parent.ItemId), 1) * CraftCount(parent);
    }

    private long ParentItemId(WorkshopIngredientNode ingredient) => ingredient.ParentIngredientId is null
        ? mainItemId
        : ingredientsById[ingredient.ParentIngredientId.Value].ItemId;
}
