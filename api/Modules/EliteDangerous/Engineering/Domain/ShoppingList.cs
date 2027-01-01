using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Ce qu'il faut réunir pour la wishlist d'un commandant : matériaux comparés à son stock, ingénieurs de chaque ligne.
// Trades : échanges conseillés chez les courtiers, avec le seul surplus.
// StockAt : date du relevé de stock, null tant que le journal n'a jamais été lu.
public sealed record ShoppingList(string CommanderFid, DateTime? StockAt, List<ShoppingMaterial> Materials, List<ShoppingLine> Lines,
    List<ShoppingCraft> Crafts, List<MaterialTrade> Trades);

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
