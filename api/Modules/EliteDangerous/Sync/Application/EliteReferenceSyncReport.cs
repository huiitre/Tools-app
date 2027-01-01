namespace Tools.Api.Modules.EliteDangerous.Sync.Application;

public sealed record EliteSyncCount(int Created, int Updated, int Deleted);

// Liaisons réécrites en bloc : seul leur nombre de lignes a un sens. SkippedIngredients : ingrédients absents du catalogue.
public sealed record EliteReferenceSyncReport(
    EliteSyncCount Items,
    EliteSyncCount Modules,
    EliteSyncCount Engineers,
    EliteSyncCount Recipes,
    EliteSyncCount Outfitting,
    int Texts,
    int Ingredients,
    int RecipeEngineers,
    int Effects,
    IReadOnlyList<string> SkippedIngredients)
{
    public string Summary() =>
        $"Objets +{Items.Created} ~{Items.Updated} -{Items.Deleted} ; modules +{Modules.Created} ~{Modules.Updated} -{Modules.Deleted} ; "
        + $"ingénieurs +{Engineers.Created} ~{Engineers.Updated} -{Engineers.Deleted} ; recettes +{Recipes.Created} ~{Recipes.Updated} -{Recipes.Deleted} ; "
        + $"équipement +{Outfitting.Created} ~{Outfitting.Updated} -{Outfitting.Deleted} ; "
        + $"noms anglais changés : {Texts} ; "
        + $"liaisons : {Ingredients} ingrédients, {RecipeEngineers} ingénieurs, {Effects} effets ; "
        + $"ingrédients ignorés : {SkippedIngredients.Count}";
}
