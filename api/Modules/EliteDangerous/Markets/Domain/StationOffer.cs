namespace Tools.Api.Modules.EliteDangerous.Markets.Domain;

// Marchandise qu'une station vend au joueur ou lui achète. Price et Quantity : prix d'achat et stock, ou prix de vente et demande.
// LargePads null : plateformes inconnues.
public sealed record StationOffer(
    long MarketId,
    string StationName,
    long SystemAddress,
    string SystemName,
    double X,
    double Y,
    double Z,
    string? Type,
    string? BodyName,
    double? DistanceLs,
    int? LargePads,
    string Symbol,
    string Name,
    string? NameFr,
    int Price,
    int Quantity,
    DateTime ObservedAt)
{
    public bool OnGround => GroundStation.Is(Type);
}
