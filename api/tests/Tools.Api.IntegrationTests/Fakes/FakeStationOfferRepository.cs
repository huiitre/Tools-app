using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Une offre à la position demandée, ou une par système demandé.
public sealed class FakeStationOfferRepository : IStationOfferRepository
{
    public Task<List<StationOffer>> FindRareGoods(GalacticPosition from, int limit) => Task.FromResult<List<StationOffer>>([Offer(1, from.X)]);

    public Task<List<StationOffer>> FindCheapGoodsBuyers(
        IReadOnlyCollection<long> systemAddresses, int maxPrice, DateTime observedAfter, int limitPerSystem) =>
        Task.FromResult(systemAddresses.Select(address => Offer(address, 0) with { Price = maxPrice }).ToList());

    public Task<List<StationPlace>> FindStations(IReadOnlyCollection<long> systemAddresses, StationService service, bool inSpace, int limitPerSystem) =>
        Task.FromResult(systemAddresses.Select(address => new StationPlace(9, service.ToString(), address, inSpace ? "Coriolis" : "OnFootSettlement", "Sol 3", 12.5, 4)).ToList());

    private static StationOffer Offer(long systemAddress, double x) => new(
        9, "Hutton Orbital", systemAddress, "Alpha Centauri", x, 0, 0, "Outpost", null, 6_784_404, 0, "huttonmug", "The Hutton Mug", null, 245, 36, DateTime.UtcNow);
}
