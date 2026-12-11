using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Workshops.Domain;

// Un ingrédient d'un objet d'atelier ; ParentIngredientId null = ingrédient direct de l'objet.
public sealed record WorkshopIngredientNode(long Id, long ItemId, long? ParentIngredientId, long QuantityObtained);

// Quantités à réunir pour un objet d'atelier fabriqué Quantity fois, sous-crafts compris.
public sealed class WorkshopQuantities(
    long mainItemId,
    long mainQuantity,
    IReadOnlyDictionary<long, WorkshopIngredientNode> ingredientsById,
    IReadOnlyDictionary<(long ItemId, long IngredientItemId), long> recipeQuantities)
{
    public static void ValidateItemQuantity(long quantity)
    {
        if (quantity <= 0) throw AppException.Validation("WORKSHOP_ITEM_QUANTITY_INVALID", "Quantity must be positive");
    }

    // Quantité de l'ingrédient pour un seul craft de son parent ; 0 s'il n'est plus dans la recette.
    public long PerCraft(WorkshopIngredientNode ingredient) =>
        recipeQuantities.GetValueOrDefault((ParentItemId(ingredient), ingredient.ItemId), 0);

    // Quantité totale : par craft, multipliée par le nombre de crafts de chaque parent jusqu'à l'objet.
    public long Required(WorkshopIngredientNode ingredient) => PerCraft(ingredient) * CraftCount(ingredient);

    // Un ingrédient crafté est celui dont les sous-ingrédients sont dans l'atelier.
    public bool IsCrafted(WorkshopIngredientNode ingredient) =>
        ingredientsById.Values.Any(node => node.ParentIngredientId == ingredient.Id);

    // Quantité obtenue saisie, plafonnée à la recette × les crafts obtenus du parent (× l'objet pour un ingrédient direct).
    public long CappedObtained(WorkshopIngredientNode ingredient, long requested)
    {
        if (requested < 0)
            throw AppException.Validation("WORKSHOP_QUANTITY_INVALID", "La quantité doit être supérieure ou égale à 0.");

        var parentCrafts = ingredient.ParentIngredientId is null
            ? mainQuantity
            : ingredientsById[ingredient.ParentIngredientId.Value].QuantityObtained;
        return Math.Min(requested, PerCraft(ingredient) * Math.Max(0, parentCrafts));
    }

    // Quantités obtenues à corriger quand l'objet passe à newQuantity : un ingrédient crafté suit la
    // proportion (division entière), un autre est ramené à son nouveau besoin s'il le dépasse.
    public Dictionary<long, long> ObtainedAfterQuantityChange(long newQuantity)
    {
        var rescaled = new WorkshopQuantities(mainItemId, newQuantity, ingredientsById, recipeQuantities);
        var changes = new Dictionary<long, long>();
        foreach (var ingredient in ingredientsById.Values.Where(node => node.QuantityObtained != 0))
        {
            if (IsCrafted(ingredient))
            {
                changes[ingredient.Id] = ingredient.QuantityObtained * newQuantity / mainQuantity;
                continue;
            }

            var required = rescaled.Required(ingredient);
            if (ingredient.QuantityObtained > required) changes[ingredient.Id] = required;
        }
        return changes;
    }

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
