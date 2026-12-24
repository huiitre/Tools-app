namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Ce qu'il faut réunir pour la wishlist d'un commandant : matériaux comparés à son stock, ingénieurs de chaque ligne.
// Trades : échanges conseillés chez les courtiers, avec le seul surplus.
// StockAt : date du relevé de stock, null tant que le journal n'a jamais été lu.
public sealed record ShoppingList(string CommanderFid, DateTime? StockAt, List<ShoppingMaterial> Materials, List<ShoppingLine> Lines, List<MaterialTrade> Trades)
{
    // shipId : seulement les lignes de ce vaisseau ; le reste de la wishlist garde quand même ses matériaux hors des échanges.
    public static ShoppingList Of(
        CommanderEngineering state, IReadOnlyList<WishlistLine> wishlist, int? shipId, IReadOnlyList<Blueprint> blueprints,
        IReadOnlyList<TraderMaterial> traderMaterials)
    {
        var recipes = blueprints.ToDictionary(blueprint => (blueprint.Target, blueprint.Name, blueprint.Experimental));
        var stock = (state.Materials?.Items ?? []).GroupBy(line => line.Symbol).ToDictionary(group => group.Key, group => group.Sum(line => line.Count));
        var standings = (state.Engineers?.Engineers ?? []).ToLookup(standing => standing.Name);
        var needs = new List<(BlueprintIngredient Ingredient, int Count, bool Shown)>();
        var lines = new List<ShoppingLine>();

        foreach (var line in wishlist)
        {
            var shown = shipId is null || line.ShipId == shipId;
            var blueprint = line.Blueprint is null ? null : recipes.GetValueOrDefault((line.Target, line.Blueprint, false));
            var experimental = line.Experimental is null ? null : recipes.GetValueOrDefault((line.Target, line.Experimental, true));
            var grades = (blueprint?.Grades ?? []).Where(entry => entry.Grade is { } grade && line.Rolls[grade - 1] > 0).ToList();

            needs.AddRange(grades.SelectMany(entry => entry.Ingredients.Select(item => (item, item.Count * line.Rolls[entry.Grade!.Value - 1], shown))));
            needs.AddRange((experimental?.Grades ?? []).SelectMany(entry => entry.Ingredients.Select(item => (item, item.Count, shown))));
            if (!shown)
            {
                continue;
            }

            var top = grades.MaxBy(entry => entry.Grade);
            var complete = (line.Blueprint is null || grades.Count == line.Rolls.Count(rolls => rolls > 0))
                && (line.Experimental is null || experimental is not null);
            lines.Add(new ShoppingLine(line.Id, top?.Grade, complete,
                [.. EngineersFor(top, experimental)
                    .Select(name => LineEngineer.Of(name, standings[name].FirstOrDefault(), top?.Grade))
                    .OrderByDescending(engineer => engineer.Ready)
                    .ThenByDescending(engineer => engineer.Rank ?? 0)
                    .ThenBy(engineer => engineer.Name, StringComparer.Ordinal)]));
        }

        var totals = needs.GroupBy(need => need.Ingredient.Symbol).ToDictionary(group => group.Key, group => group.Sum(need => need.Count));
        var materials = needs
            .Where(need => need.Shown)
            .GroupBy(need => need.Ingredient.Symbol)
            .Select(group =>
            {
                var item = group.First().Ingredient;
                var needed = group.Sum(need => need.Count);
                var owned = stock.GetValueOrDefault(group.Key);
                return new ShoppingMaterial(item.Symbol, item.Name, item.NameFr, item.Family, item.Grade, needed, owned, Math.Max(0, needed - owned), 0);
            })
            .OrderByDescending(material => material.Missing > 0)
            .ThenByDescending(material => material.Grade ?? 0)
            .ThenBy(material => material.Name, StringComparer.Ordinal)
            .ToList();

        var trades = new MaterialTrader(traderMaterials, stock, totals)
            .Plan(materials.ToDictionary(material => material.Symbol, material => material.Missing));
        var received = trades.ToLookup(trade => trade.Receive.Symbol, trade => trade.Receive.Count);
        return new ShoppingList(state.CommanderFid, state.Materials?.At,
            [.. materials.Select(material => material with { Uncovered = Math.Max(0, material.Missing - received[material.Symbol].Sum()) })],
            lines, trades);
    }

    // Ceux qui font le plan et l'expérimental en une visite ; à défaut, ceux du plan.
    private static List<string> EngineersFor(BlueprintGrade? top, Blueprint? experimental)
    {
        var forExperimental = (experimental?.Grades ?? []).SelectMany(entry => entry.Engineers).Distinct().ToList();
        if (top is null)
        {
            return forExperimental;
        }
        var both = top.Engineers.Intersect(forExperimental).ToList();
        return both.Count > 0 ? both : top.Engineers;
    }
}

// Uncovered : ce qui manque encore une fois les échanges faits.
public sealed record ShoppingMaterial(
    string Symbol, string Name, string? NameFr, string Family, int? Grade, int Needed, int Owned, int Missing, int Uncovered);

// TopGrade : grade le plus haut voulu, null pour un expérimental seul.
// Complete : faux si une recette voulue manque aux données de référence, ses matériaux ne sont alors pas comptés.
public sealed record ShoppingLine(long LineId, int? TopGrade, bool Complete, List<LineEngineer> Engineers);

// Progress : null si le commandant n'a jamais croisé l'ingénieur. Ready : débloqué, au rang du grade voulu.
public sealed record LineEngineer(string Name, string? Progress, int? Rank, bool Ready)
{
    public static LineEngineer Of(string name, EngineerStanding? standing, int? grade) =>
        new(name, standing?.Progress, standing?.Rank, standing?.Progress == "Unlocked" && (standing.Rank ?? 0) >= (grade ?? 0));
}
