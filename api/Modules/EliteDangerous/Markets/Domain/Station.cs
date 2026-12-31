namespace Tools.Api.Modules.EliteDangerous.Markets.Domain;

// Station relevée à l'amarrage d'un joueur. BodyName null : astre inconnu, EDDN ne le donne pas. ObservedAt : heure du jeu, en UTC.
public sealed record Station(
    long MarketId,
    string Name,
    string SystemName,
    long SystemAddress,
    double X,
    double Y,
    double Z,
    string? Type,
    double? DistanceLs,
    int? SmallPads,
    int? MediumPads,
    int? LargePads,
    IReadOnlyList<StationService> Services,
    string? BodyName,
    bool FactionAtWar,
    DateTime ObservedAt);
