using System.Text.RegularExpressions;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Application;

// Fusionne les sources, données dans leur ordre de priorité. Une seule règle : la première source qui a un objet
// en donne les valeurs, les suivantes ne remplissent que les champs vides ; une recette ou un module vient
// entier de la première source qui l'a. Tout écart est rendu en avertissement, jamais corrigé en silence.
// Un objet à symbole inconnu mais au nom anglais déjà connu est ce même objet : EDEngineer n'a pas les symboles du journal.
// Ingénieurs fusionnés par nom ; un nom de recette inconnu est rattaché au nom sans surnom (« Tod McQuinn » = « Tod 'The Blaster' McQuinn »).
// Codes du journal rattachés aux recettes de vaisseau par module et nom, la première source qui les a l'emporte.
public static class EliteDataMerger
{
    public static (EliteCatalogue Catalogue, List<string> Warnings) Merge(
        IReadOnlyList<(string Code, EliteSourceData Data)> sources)
    {
        var warnings = new List<string>();
        var items = new Dictionary<string, (EliteItem Item, string Source)>();
        var modules = new Dictionary<long, EliteModule>();
        var recipes = new Dictionary<(RecipeKind, string, string, int?), EliteRecipe>();
        var engineers = new Dictionary<string, EliteEngineer>();
        var codes = new Dictionary<(string, string), IReadOnlyList<string>>();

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

            foreach (var engineer in data.Engineers)
            {
                engineers[engineer.Name] = engineers.TryGetValue(engineer.Name, out var known) ? FillBlanks(known, engineer) : engineer;
            }

            foreach (var entry in data.RecipeCodes)
            {
                codes.TryAdd((entry.Target, entry.Name), entry.Codes);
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

        var finalRecipes = AttachCodes(ResolveEngineers([.. recipes.Values], engineers, warnings), codes, warnings);

        foreach (var recipe in finalRecipes)
        {
            foreach (var ingredient in recipe.Ingredients.Where(ingredient => !items.ContainsKey(ingredient.Symbol)))
            {
                warnings.Add($"Ingrédient absent du catalogue : {ingredient.Symbol} dans {recipe.Target} / {recipe.Name}.");
            }
        }

        return (new EliteCatalogue(
            [.. items.Values.Select(entry => entry.Item).OrderBy(item => item.Symbol, StringComparer.Ordinal)],
            [.. modules.Values.OrderBy(module => module.FdevId)],
            finalRecipes,
            [.. engineers.Values.OrderBy(engineer => engineer.Name, StringComparer.Ordinal)],
            [.. sources.SelectMany(source => source.Data.Outfitting)
                .DistinctBy(entry => (entry.Kind, entry.Key))
                .OrderBy(entry => entry.Kind).ThenBy(entry => entry.Key, StringComparer.Ordinal)]), warnings);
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

    private static List<EliteRecipe> ResolveEngineers(
        List<EliteRecipe> recipes, Dictionary<string, EliteEngineer> engineers, List<string> warnings)
    {
        if (engineers.Count == 0)
        {
            return recipes;
        }
        var byShortName = engineers.Keys
            .GroupBy(WithoutNickname, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1)
            .ToDictionary(group => group.Key, group => group.Single(), StringComparer.OrdinalIgnoreCase);
        var unknown = new SortedSet<string>(StringComparer.Ordinal);

        string Resolve(string name)
        {
            if (engineers.ContainsKey(name))
            {
                return name;
            }
            if (byShortName.TryGetValue(WithoutNickname(name), out var known))
            {
                return known;
            }
            unknown.Add(name);
            return name;
        }

        var resolved = recipes.Select(recipe => recipe with { Engineers = [.. recipe.Engineers.Select(Resolve)] }).ToList();
        warnings.AddRange(unknown.Select(name => $"Ingénieur inconnu des sources d'ingénieurs : {name}."));
        return resolved;
    }

    private static List<EliteRecipe> AttachCodes(
        List<EliteRecipe> recipes, Dictionary<(string, string), IReadOnlyList<string>> codes, List<string> warnings)
    {
        var used = new HashSet<(string, string)>();
        var attached = recipes.Select(recipe =>
        {
            var key = (recipe.Target, recipe.Name);
            if (recipe.Kind is not (RecipeKind.ShipBlueprint or RecipeKind.ShipExperimental) || !codes.TryGetValue(key, out var found))
            {
                return recipe;
            }
            used.Add(key);
            return recipe with { JournalCodes = found };
        }).ToList();
        warnings.AddRange(codes.Keys.Where(key => !used.Contains(key)).Order()
            .Select(key => $"Codes du journal sans recette : {key.Item1} / {key.Item2}."));
        return attached;
    }

    // « Tod 'The Blaster' McQuinn » → « Tod McQuinn ».
    private static string WithoutNickname(string name) =>
        string.Join(' ', Regex.Replace(name, "'[^']*'", " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static EliteEngineer FillBlanks(EliteEngineer kept, EliteEngineer other) => kept with
    {
        FdevId = kept.FdevId ?? other.FdevId,
        System = kept.System ?? other.System,
        SystemAddress = kept.SystemAddress ?? other.SystemAddress,
        MarketId = kept.MarketId ?? other.MarketId,
        Base = kept.Base ?? other.Base,
        Body = kept.Body ?? other.Body,
        X = kept.X ?? other.X,
        Y = kept.Y ?? other.Y,
        Z = kept.Z ?? other.Z,
        Discovery = kept.Discovery ?? other.Discovery,
        Meeting = kept.Meeting ?? other.Meeting,
        Unlock = kept.Unlock ?? other.Unlock,
        Reputation = kept.Reputation ?? other.Reputation,
        PermitRequired = kept.PermitRequired ?? other.PermitRequired,
        Odyssey = kept.Odyssey ?? other.Odyssey
    };

    private static EliteItem FillBlanks(EliteItem kept, EliteItem other) => kept with
    {
        Category = kept.Category ?? other.Category,
        Grade = kept.Grade ?? other.Grade,
        FdevId = kept.FdevId ?? other.FdevId,
        Origins = kept.Origins.Count > 0 ? kept.Origins : other.Origins
    };
}
