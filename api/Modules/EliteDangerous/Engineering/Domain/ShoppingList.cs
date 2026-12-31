using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Ce qu'il faut réunir pour la wishlist d'un commandant : matériaux comparés à son stock, ingénieurs de chaque ligne.
// Trades : échanges conseillés chez les courtiers, avec le seul surplus.
// StockAt : date du relevé de stock, null tant que le journal n'a jamais été lu.
public sealed record ShoppingList(string CommanderFid, DateTime? StockAt, List<ShoppingMaterial> Materials, List<ShoppingLine> Lines,
    List<ShoppingCraft> Crafts, List<MaterialTrade> Trades)
{
    // shipId, buildId : seulement les lignes de ce vaisseau ou de ce projet ; le reste de la wishlist garde quand même ses matériaux hors des échanges.
    public static ShoppingList Of(
        CommanderState state, IReadOnlyList<WishlistLine> wishlist, IReadOnlyList<CraftWish> wishes, int? shipId,
        ShoppingReferences references, long? buildId = null)
    {
        var stock = state.Stock();
        var standings = (state.Engineers?.Engineers ?? []).ToLookup(standing => standing.Name);
        var needs = new List<Need>();
        var lines = new List<ShoppingLine>();
        var works = new List<Work>();
        var lineWorks = new Dictionary<long, Work>();
        bool IsShown(WishlistLine line) => (shipId is null || line.ShipId == shipId) && (buildId is null || line.BuildId == buildId);
        // Le vaisseau ou le projet montré est compté comme fait en premier.
        var plan = RollPlan.Of(wishlist.OrderByDescending(IsShown), references.Blueprints, state.Engineers);

        // Vaisseaux et projets dans l'ordre de la wishlist ; ce qui n'a pas de vaisseau en dernier.
        var projects = wishlist
            .Select(line => (line.ShipId, line.BuildId))
            .Distinct()
            .OrderBy(project => project is (null, null))
            .ToList();

        foreach (var line in wishlist)
        {
            var shown = IsShown(line);
            var (rolls, after) = plan[line.Id];
            var blueprint = references.Blueprints.Find(line.Target, line.Blueprint, false);
            var experimental = references.Blueprints.Find(line.Target, line.Experimental, true);
            var grades = (blueprint?.Grades ?? []).Where(entry => entry.Grade is { } grade && rolls[grade - 1] > 0).ToList();

            List<WorkStep> steps =
            [
                .. grades.OrderBy(entry => entry.Grade).Select(entry => new WorkStep(entry.Grade, Times(entry.Ingredients, rolls[entry.Grade!.Value - 1]))),
                .. (experimental?.Grades ?? []).Select(entry => new WorkStep(null, entry.Ingredients))
            ];
            var lineNeeds = steps.SelectMany(step => step.Needs).ToList();
            needs.AddRange(lineNeeds.Select(item => new Need(item, item.Count, shown)));
            if (!shown)
            {
                continue;
            }

            var top = grades.MaxBy(entry => entry.Grade);
            var complete = (line.Blueprint is null || grades.Count == rolls.Count(count => count > 0))
                && (line.Experimental is null || experimental is not null);
            var engineers = ToLineEngineers(EngineersFor(top, experimental), standings, top?.Grade);
            lines.Add(new ShoppingLine(line.Id, top?.Grade, rolls, complete, engineers) { ShipId = line.ShipId, BuildId = line.BuildId });
            var work = new Work(projects.IndexOf((line.ShipId, line.BuildId)), line.Id, engineers.Any(engineer => engineer.Unlocked), after, steps);
            works.Add(work);
            lineWorks[line.Id] = work;
        }

        // Une recette hors vaisseau ne dépend d'aucun vaisseau : montrée seulement sans filtre.
        var unfiltered = shipId is null && buildId is null;
        var crafts = new List<ShoppingCraft>();
        var craftWorks = new List<Work>();
        foreach (var wish in wishes)
        {
            var recipe = references.Crafts.FirstOrDefault(candidate => candidate.Matches(wish));
            needs.AddRange((recipe?.Ingredients ?? []).Select(item => new Need(item, item.Count * wish.Quantity, unfiltered)));
            if (unfiltered)
            {
                var engineers = ToLineEngineers(recipe?.Engineers ?? [], standings, null);
                crafts.Add(new ShoppingCraft(wish.Kind, wish.Target, wish.Name, wish.Grade, recipe is not null, engineers));
                craftWorks.Add(new Work(projects.Count, null, engineers.Count == 0 || engineers.Any(engineer => engineer.Unlocked), null,
                    [new WorkStep(null, Times(recipe?.Ingredients ?? [], wish.Quantity))]));
            }
        }

        var totals = needs.GroupBy(need => need.Ingredient.Symbol).ToDictionary(group => group.Key, group => group.Sum(need => need.Count));
        var materials = ToMaterials(needs.Where(need => need.Shown), stock);
        var allocator = new WorkAllocator(stock, new MaterialTrader(references.TraderMaterials, stock, totals));
        var readiness = allocator.Allocate([.. works, .. craftWorks]);
        var trades = allocator.Trades;
        var received = trades.ToLookup(trade => trade.Receive.Symbol, trade => trade.Receive.Count);
        return new ShoppingList(state.CommanderFid, state.Materials?.At,
            [.. materials.Select(material => material with { Uncovered = Math.Max(0, material.Missing - received[material.Symbol].Sum()) })],
            [.. lines.Select(line => line with { Readiness = line.Complete ? readiness[lineWorks[line.LineId]] : null })],
            [.. crafts.Select((craft, index) => craft with { Readiness = craft.Complete ? readiness[craftWorks[index]] : null })],
            trades);
    }

    private static List<BlueprintIngredient> Times(IEnumerable<BlueprintIngredient> ingredients, int count) =>
        [.. ingredients.Select(item => item with { Count = item.Count * count })];

    // Besoin de chaque matériau comparé au stock : ce qui manque d'abord, puis les plus hauts grades.
    private static List<ShoppingMaterial> ToMaterials(IEnumerable<Need> needs, Dictionary<string, int> stock) =>
    [
        .. needs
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
    ];

    private static List<LineEngineer> ToLineEngineers(IEnumerable<string> names, ILookup<string, EngineerStanding> standings, int? grade) =>
    [
        .. names
            .Select(name => LineEngineer.Of(name, standings[name].FirstOrDefault(), grade))
            .OrderByDescending(engineer => engineer.Ready)
            .ThenByDescending(engineer => engineer.Rank ?? 0)
            .ThenBy(engineer => engineer.Name, StringComparer.Ordinal)
    ];

    // Expérimental seul : tous ceux qui le font.
    private static List<string> EngineersFor(BlueprintGrade? top, Blueprint? experimental) =>
        top?.EngineersWith(experimental) ?? [.. (experimental?.Grades ?? []).SelectMany(entry => entry.Engineers).Distinct()];

    // Shown : faux pour une ligne hors du filtre, dont le besoin réserve quand même ses matériaux.
    private sealed record Need(BlueprintIngredient Ingredient, int Count, bool Shown);
}

// Données de référence du calcul.
public sealed record ShoppingReferences(
    BlueprintIndex Blueprints, IReadOnlyList<CraftRecipe> Crafts, IReadOnlyList<TraderMaterial> TraderMaterials);

// Uncovered : ce qui manque encore une fois les échanges faits.
public sealed record ShoppingMaterial(
    string Symbol, string Name, string? NameFr, string Family, int? Grade, int Needed, int Owned, int Missing, int Uncovered);

// TopGrade : grade le plus haut voulu, null pour un expérimental seul.
// Rolls : essais à prévoir pour les grades 1 à 5, calculés ou réglés à la main.
// Complete : faux si une recette voulue manque aux données de référence, ses matériaux ne sont alors pas comptés.
// Readiness : null si la ligne n'est pas complète.
public sealed record ShoppingLine(long LineId, int? TopGrade, List<int> Rolls, bool Complete, List<LineEngineer> Engineers)
{
    public int? ShipId { get; init; }
    public long? BuildId { get; init; }
    public Readiness? Readiness { get; init; }
}

// Recette voulue hors vaisseau. Complete : faux si elle manque aux données de référence. Engineers : vide si aucun n'est requis.
public sealed record ShoppingCraft(
    string Kind, string Target, string Name, int? Grade, bool Complete, List<LineEngineer> Engineers)
{
    public Readiness? Readiness { get; init; }
}

// Progress : null si le commandant n'a jamais croisé l'ingénieur. Ready : débloqué, au rang du grade voulu.
public sealed record LineEngineer(string Name, string? Progress, int? Rank, bool Ready)
{
    internal bool Unlocked => Progress == EngineerProgress.Unlocked;

    public static LineEngineer Of(string name, EngineerStanding? standing, int? grade) =>
        new(name, standing?.Progress, standing?.Rank, standing?.Progress == EngineerProgress.Unlocked && (standing.Rank ?? 0) >= (grade ?? 0));
}
