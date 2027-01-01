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

public sealed record MaterialTrade(string Family, TradeSide Give, TradeSide Receive)
{
    public static MaterialTrade Of(TraderMaterial give, int given, TraderMaterial receive, int received) =>
        new(give.Family, Side(give, given), Side(receive, received));

    private static TradeSide Side(TraderMaterial material, int count) =>
        new(material.Symbol, material.Name, material.NameFr, material.Category, material.Grade, count);
}
