namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Ce que les échanges doivent couvrir. Reserved : ce que demande toute la wishlist, jamais donné, même hors du filtre.
public sealed record TradeProblem(
    IReadOnlyList<TraderMaterial> Materials, IReadOnlyDictionary<string, int> Stock, IReadOnlyDictionary<string, int> Reserved, IReadOnlyList<Work> Works)
{
    public int Owned(string symbol) => Stock.GetValueOrDefault(symbol);

    public int Surplus(string symbol) => Math.Max(0, Owned(symbol) - Reserved.GetValueOrDefault(symbol));

    public int Room(TraderMaterial material) => Math.Max(0, material.MaxStock - Owned(material.Symbol));

    // Remplissage du stock, de 0 à 1 : un stock plein ne se ramasse plus.
    public double Fill(TraderMaterial material) => Math.Min(1, (double)Owned(material.Symbol) / material.MaxStock);

    public Dictionary<string, int> Missing() => Works
        .SelectMany(work => work.Steps)
        .SelectMany(step => step.Needs)
        .GroupBy(need => need.Symbol)
        .Select(group => (Symbol: group.Key, Count: group.Sum(need => need.Count) - Owned(group.Key)))
        .Where(missing => missing.Count > 0)
        .ToDictionary(missing => missing.Symbol, missing => missing.Count);

    // Échanges qui donnent un surplus contre un matériau manquant.
    public List<PossibleTrade> PossibleTrades()
    {
        var missing = Missing();
        return
        [
            .. from receive in Materials
               where missing.ContainsKey(receive.Symbol)
               from give in Materials
               let trade = PossibleTrade.Of(give, receive, Surplus(give.Symbol), missing[receive.Symbol], Room(receive))
               where trade is not null
               select trade
        ];
    }
}

// Échange au taux du courtier, répété MaxTimes fois au plus.
public sealed record PossibleTrade(TraderMaterial Give, TraderMaterial Receive, int GiveCount, int ReceiveCount, int MaxTimes)
{
    public static PossibleTrade? Of(TraderMaterial give, TraderMaterial receive, int surplus, int missing, int room)
    {
        if (give.RateTo(receive) is not { } rate)
        {
            return null;
        }
        var wanted = (missing + rate.Receive - 1) / rate.Receive;
        var times = Math.Min(wanted, Math.Min(surplus / rate.Give, room / rate.Receive));
        return times <= 0 ? null : new PossibleTrade(give, receive, rate.Give, rate.Receive, times);
    }

    public MaterialTrade Times(int times) => MaterialTrade.Of(Give, times * GiveCount, Receive, times * ReceiveCount);
}

// Ready : travaux faisables en entier, tous en même temps, une fois ces échanges faits.
public sealed record TradePlan(List<MaterialTrade> Trades, List<Work> Ready);
