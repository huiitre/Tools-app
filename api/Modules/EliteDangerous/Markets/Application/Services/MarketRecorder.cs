using Tools.Api.Modules.EliteDangerous.Common.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.Modules.EliteDangerous.Markets.Application.Services;

// Enregistre les stations et leurs marchés, sauf les fleet carriers.
public sealed class MarketRecorder(IStationMarketRepository repository)
{
    public Task RecordStation(Station station, DateTime utcNow) =>
        station.HasMarket && IsRecordable(station.MarketId, station.ObservedAt, utcNow)
            ? repository.SaveStation(station)
            : Task.CompletedTask;

    public Task RecordMarket(StationMarket market, DateTime utcNow) =>
        IsRecordable(market.MarketId, market.ObservedAt, utcNow) ? repository.SaveMarket(market) : Task.CompletedTask;

    private static bool IsRecordable(long marketId, DateTime observedAt, DateTime utcNow) =>
        !FleetCarrierMarket.Is(marketId) && !PlayerClock.IsAhead(observedAt, utcNow);
}
