namespace Tools.Api.Modules.EliteDangerous.Markets.Domain;

// Station où se rendre dans un système. LargePads null : plateformes inconnues.
public sealed record StationPlace(long MarketId, string StationName, long SystemAddress, string? Type, string? BodyName, double? DistanceLs, int? LargePads)
{
    public bool OnGround => GroundStation.Is(Type);
}
