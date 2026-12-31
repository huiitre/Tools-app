using Tools.Api.Modules.EliteDangerous.Common.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Services;

// Enregistre les stations qui ont un service suivi et leurs marchés, sauf les fleet carriers.
public sealed class MarketRecorder(IStationMarketRepository repository)
{
    // Le jeu donne à ces vaisseaux un type de base au sol, à l'amarrage seulement.
    private const string StrongholdCarrierName = "Stronghold Carrier";
    private const string MegaShipType = "MegaShip";

    public Task RecordStation(Station station, DateTime utcNow) =>
        station.Services.Count > 0 && IsRecordable(station.MarketId, station.ObservedAt, utcNow)
            ? repository.SaveStation(station.Name == StrongholdCarrierName ? station with { Type = MegaShipType } : station)
            : Task.CompletedTask;

    // Vrai si le marché a été enregistré.
    public Task<bool> RecordMarket(StationMarket market, DateTime utcNow) =>
        IsRecordable(market.MarketId, market.ObservedAt, utcNow) ? repository.SaveMarket(market) : Task.FromResult(false);

    private static bool IsRecordable(long marketId, DateTime observedAt, DateTime utcNow) =>
        !FleetCarrierMarket.Is(marketId) && !PlayerClock.IsAhead(observedAt, utcNow);
}
