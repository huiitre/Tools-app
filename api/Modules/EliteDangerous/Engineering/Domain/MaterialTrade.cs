namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Matériau des données de référence, tel que le voit un courtier : il s'échange contre ceux de sa famille.
public sealed record TraderMaterial(string Symbol, string Name, string? NameFr, string Family, string? Category, int Grade)
{
    // Les courtiers refusent les matériaux gardiens et thargoïdes, sans catégorie ordinaire.
    public bool Tradeable => Category is not (null or "None") && !Category.Contains("Thargoid", StringComparison.Ordinal);

    // Quantité maximale transportable, selon le grade.
    public int MaxStock => 350 - 50 * Grade;

    // Valeur au courtier : un matériau en vaut trois du grade juste en dessous.
    public int Worth => Power(3, Grade - 1);

    // Quantités données et reçues pour un échange, réduites (6 contre 1, 2 contre 9) ; null si l'échange est impossible.
    public (int Give, int Receive)? RateTo(TraderMaterial target)
    {
        if (Symbol == target.Symbol || Family != target.Family || !Tradeable || !target.Tradeable)
        {
            return null;
        }
        var give = target.Grade > Grade ? Power(6, target.Grade - Grade) : 1;
        var receive = target.Grade < Grade ? Power(3, Grade - target.Grade) : 1;
        if (Category == target.Category)
        {
            return (give, receive);
        }
        // Autre catégorie : six fois plus cher ; 6 contre 3, 9, 27 ou 81 se réduit par 3.
        return receive > 1 ? (2, receive / 3) : (give * 6, 1);
    }

    private static int Power(int value, int exponent) => Enumerable.Repeat(value, exponent).Aggregate(1, (total, factor) => total * factor);
}

// Category : ligne du matériau chez le courtier.
public sealed record TradeSide(string Symbol, string Name, string? NameFr, string? Category, int Grade, int Count);

public sealed record MaterialTrade(string Family, TradeSide Give, TradeSide Receive);

// Échanges couvrant les manques avec le surplus, sans jamais entamer ce que la wishlist demande.
public sealed class MaterialTrader(IReadOnlyList<TraderMaterial> materials, IReadOnlyDictionary<string, int> stock, IReadOnlyDictionary<string, int> needs)
{
    private Dictionary<string, int> _spare = materials.ToDictionary(
        material => material.Symbol,
        material => Math.Max(0, stock.GetValueOrDefault(material.Symbol) - needs.GetValueOrDefault(material.Symbol)));
    private Dictionary<string, int> _received = [];

    // Monter vers une autre catégorie (36 contre 1 au mieux) vient en dernier recours, avec ce que les autres échanges ont laissé.
    public List<MaterialTrade> Plan(IReadOnlyDictionary<string, int> missing) => Plan(missing.ToDictionary(), lastResort: true);

    // Familles dont les échanges comblent tous les manques ; les autres ne dépensent rien.
    public List<MaterialTrade> PlanCoveredFamilies(IReadOnlyDictionary<string, int> missing) =>
        [.. materials
            .Where(material => missing.ContainsKey(material.Symbol))
            .GroupBy(material => material.Family)
            .SelectMany(family => TryPlan(family.ToDictionary(material => material.Symbol, material => missing[material.Symbol]), lastResort: true) ?? [])];

    // Tout ou rien : null, sans rien dépenser, si les échanges ne couvrent pas tout.
    public List<MaterialTrade>? TryPlan(IReadOnlyDictionary<string, int> missing, bool lastResort)
    {
        var (spare, received) = (_spare.ToDictionary(), _received.ToDictionary());
        var remaining = missing.ToDictionary();
        var trades = Plan(remaining, lastResort);
        if (remaining.Values.All(count => count <= 0))
        {
            return trades;
        }
        (_spare, _received) = (spare, received);
        return null;
    }

    // remaining : ce qui manque encore, diminué au fil des échanges.
    private List<MaterialTrade> Plan(Dictionary<string, int> remaining, bool lastResort)
    {
        var targets = materials
            .Where(material => remaining.GetValueOrDefault(material.Symbol) > 0)
            .OrderByDescending(material => material.Grade)
            .ThenBy(material => material.Name, StringComparer.Ordinal)
            .ToList();
        var trades = targets.SelectMany(target => Cover(target, remaining, lastResort: false)).ToList();
        if (lastResort)
        {
            trades.AddRange(targets.SelectMany(target => Cover(target, remaining, lastResort: true)).ToList());
        }
        return trades;
    }

    private List<MaterialTrade> Cover(TraderMaterial target, Dictionary<string, int> remaining, bool lastResort)
    {
        var trades = new List<MaterialTrade>();
        while (remaining[target.Symbol] > 0)
        {
            var room = target.MaxStock - stock.GetValueOrDefault(target.Symbol) - _received.GetValueOrDefault(target.Symbol);
            var best = materials
                .Where(source => IsLastResort(source, target) == lastResort)
                .Select(source => Offer.Of(source, target, _spare[source.Symbol], remaining[target.Symbol], room))
                .OfType<Offer>()
                .OrderByDescending(offer => offer.Source.Category == target.Category && offer.Source.Grade > target.Grade)
                .ThenBy(offer => offer.WorthPerUsefulUnit)
                .ThenByDescending(offer => offer.Source.Grade)
                .ThenByDescending(offer => (decimal)stock.GetValueOrDefault(offer.Source.Symbol) / offer.Source.MaxStock)
                .ThenBy(offer => offer.Source.Symbol, StringComparer.Ordinal)
                .FirstOrDefault();
            if (best is null)
            {
                break;
            }
            _spare[best.Source.Symbol] -= best.Give;
            remaining[target.Symbol] -= best.Useful;
            _received[target.Symbol] = _received.GetValueOrDefault(target.Symbol) + best.Receive;
            trades.Add(new MaterialTrade(target.Family, Side(best.Source, best.Give), Side(target, best.Receive)));
        }
        return trades;
    }

    private static bool IsLastResort(TraderMaterial source, TraderMaterial target) =>
        source.Category != target.Category && source.Grade < target.Grade;

    private static TradeSide Side(TraderMaterial material, int count) =>
        new(material.Symbol, material.Name, material.NameFr, material.Category, material.Grade, count);

    // Useful : part reçue qui comble vraiment le manque, le reste ne justifie pas de donner davantage.
    private sealed record Offer(TraderMaterial Source, int Give, int Receive, int Useful)
    {
        public decimal WorthPerUsefulUnit => (decimal)Give * Source.Worth / Useful;

        public static Offer? Of(TraderMaterial source, TraderMaterial target, int spare, int missing, int room)
        {
            if (source.RateTo(target) is not { } rate)
            {
                return null;
            }
            var wanted = (missing + rate.Receive - 1) / rate.Receive;
            var times = Math.Min(wanted, Math.Min(spare / rate.Give, room / rate.Receive));
            return times <= 0 ? null : new Offer(source, times * rate.Give, times * rate.Receive, Math.Min(missing, times * rate.Receive));
        }
    }
}
