using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Application;

// Fusionne les sources, données dans leur ordre de priorité. Une seule règle : la première source qui a un objet
// en donne les valeurs, les suivantes ne remplissent que les champs vides ; une recette ou un module vient
// entier de la première source qui l'a. Tout écart est rendu en avertissement, jamais corrigé en silence.
// Un objet à symbole inconnu mais au nom anglais déjà connu est ce même objet : EDEngineer n'a pas les symboles du journal.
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
            var aliases = Aliases(data.Items, items, code, warnings);

            foreach (var source in data.Items)
            {
                var item = aliases.TryGetValue(source.Symbol, out var symbol) ? source with { Symbol = symbol } : source;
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

            foreach (var source in data.Recipes)
            {
                var recipe = aliases.Count == 0 ? source : source with
                {
                    Ingredients = [.. source.Ingredients.Select(ingredient =>
                        aliases.TryGetValue(ingredient.Symbol, out var symbol) ? ingredient with { Symbol = symbol } : ingredient)]
                };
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

    // Symbole d'une source → symbole déjà connu portant le même nom anglais ; un nom ambigu n'est pas rattaché.
    private static Dictionary<string, string> Aliases(
        IReadOnlyList<EliteItem> incoming, Dictionary<string, (EliteItem Item, string Source)> known, string code, List<string> warnings)
    {
        var byName = known.Values
            .GroupBy(entry => entry.Item.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(entry => entry.Item.Symbol).ToList(), StringComparer.OrdinalIgnoreCase);
        var aliases = new Dictionary<string, string>();
        foreach (var item in incoming.Where(item => !known.ContainsKey(item.Symbol)))
        {
            if (!byName.TryGetValue(item.Name, out var symbols))
            {
                continue;
            }
            if (symbols.Count == 1)
            {
                aliases[item.Symbol] = symbols[0];
            }
            else
            {
                warnings.Add($"{code} : « {item.Name} » ({item.Symbol}) correspond à {string.Join(", ", symbols)}, gardé à part.");
            }
        }
        return aliases;
    }

    private static EliteItem FillBlanks(EliteItem kept, EliteItem other) => kept with
    {
        Category = kept.Category ?? other.Category,
        Grade = kept.Grade ?? other.Grade,
        FdevId = kept.FdevId ?? other.FdevId,
        Origins = kept.Origins.Count > 0 ? kept.Origins : other.Origins
    };
}
