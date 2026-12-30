namespace Tools.Api.Modules.EliteDangerous.Markets.Domain;

// Marché d'une station, relevé par un joueur. IsComplete : une marchandise absente n'y est plus échangée ; sinon, on n'en sait rien.
public sealed record StationMarket(
    long MarketId,
    string StationName,
    string SystemName,
    DateTime ObservedAt,
    bool IsComplete,
    IReadOnlyList<MarketCommodity> Commodities);

// BuyPrice : payé par le joueur ; SellPrice : reçu par le joueur.
public sealed record MarketCommodity(string Symbol, int BuyPrice, int SellPrice, int Stock, int Demand)
{
    // Le fichier du jeu liste aussi les marchandises que la station n'échange pas, avec un prix mais ni stock ni demande.
    public bool IsTraded => Stock > 0 || Demand > 0;
}
