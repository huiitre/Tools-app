using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Application;

// Fusionne les sources, données dans leur ordre de priorité. Une seule règle : la première source qui a un objet
// en donne les valeurs, les suivantes ne remplissent que les champs vides ; une recette ou un module vient
// entier de la première source qui l'a. Tout écart est rendu en avertissement, jamais corrigé en silence.
public static class EliteDataMerger
{
    public static (EliteCatalogue Catalogue, List<string> Warnings) Merge(
        IReadOnlyList<(string Code, EliteSourceData Data)> sources)
    {
        var warnings = new List<string>();
        var items = new Dictionary<string, (EliteItem Item, string Source)>();
        var modules = new Dictionary<long, EliteModule>();
        var recipes = new Dictionary<(RecipeKind, string, string, int?), EliteRecipe>();

        foreach (var (code, data) in sources)
        {
            warnings.AddRange(data.Warnings);

            foreach (var item in data.Items)
            {
                if (!items.TryGetValue(item.Symbol, out var known))
                {
                    items[item.Symbol] = (item, code);
                    continue;
                }
                if (known.Source == "eddiscovery-fixed")
                {
                    warnings.Add($"Donnée fixe devenue redondante : {item.Symbol} existe aussi dans {code}, la retirer du fichier fixe.");
                }
                if (known.Item.Family != item.Family || (known.Item.Grade is not null && item.Grade is not null && known.Item.Grade != item.Grade))
                {
                    warnings.Add($"Désaccord sur {item.Symbol} : {known.Source} ({known.Item.Family}, grade {known.Item.Grade}) retenu contre {code} ({item.Family}, grade {item.Grade}).");
                }
                items[item.Symbol] = (FillBlanks(known.Item, item), known.Source);
            }

            foreach (var module in data.Modules)
            {
                modules.TryAdd(module.FdevId, module);
            }

            foreach (var recipe in data.Recipes)
            {
                recipes.TryAdd((recipe.Kind, recipe.Target, recipe.Name, recipe.Grade), recipe);
            }
        }

        foreach (var recipe in recipes.Values)
        {
            foreach (var ingredient in recipe.Ingredients.Where(ingredient => !items.ContainsKey(ingredient.Symbol)))
            {
                warnings.Add($"Ingrédient absent du catalogue : {ingredient.Symbol} dans {recipe.Target} / {recipe.Name}.");
            }
        }

        return (new EliteCatalogue(
            [.. items.Values.Select(entry => entry.Item).OrderBy(item => item.Symbol, StringComparer.Ordinal)],
            [.. modules.Values.OrderBy(module => module.FdevId)],
            [.. recipes.Values]), warnings);
    }

    private static EliteItem FillBlanks(EliteItem kept, EliteItem other) => kept with
    {
        Category = kept.Category ?? other.Category,
        Grade = kept.Grade ?? other.Grade,
        FdevId = kept.FdevId ?? other.FdevId,
        Origins = kept.Origins.Count > 0 ? kept.Origins : other.Origins
    };
}
