using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Services;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Formes relevées sur EDDN le 30/12/2026.
public sealed class MarketTests
{
    private const string MarketJson = """
        {"timestamp":"2026-12-30T22:24:46Z","systemName":"Aries Dark Region HX-K b8-2","stationName":"Triquetrum","marketId":4373639683,
         "commodities":[
           {"name":"AdvancedCatalysers","meanPrice":2863,"buyPrice":2347,"stock":372468,"stockBracket":1,"sellPrice":2266,"demand":1,"demandBracket":0},
           {"name":"gold","meanPrice":47609,"buyPrice":0,"stock":0,"stockBracket":"","sellPrice":48000,"demand":1200,"demandBracket":2},
           {"name":"advert1","meanPrice":4542,"buyPrice":4500,"stock":0,"stockBracket":0,"sellPrice":4400,"demand":0,"demandBracket":0}]}
        """;

    private const string DockingJson = """
        {"timestamp":"2026-12-30T22:24:46Z","event":"Docked","StationName":"Triquetrum","StationType":"Coriolis",
         "StarSystem":"Aries Dark Region HX-K b8-2","SystemAddress":5067658175841,"MarketID":4373639683,"DistFromStarLS":14.22182,
         "LandingPads":{"Small":7,"Medium":12,"Large":6},"StationFaction":{"Name":"A","FactionState":"CivilWar"},"StationServices":["dock","commodities","Powerplay","exploration","searchrescue"],"StarPos":[-102.65625,-197.28125,-173.9375]}
        """;

    private static readonly DateTime Now = new(2026, 12, 30, 22, 30, 0, DateTimeKind.Utc);

    private static StationMarket ReadMarket(string gameVersion) => EddnMarketHandler.ReadMarket(
        new EddnMessage("commodity", null, gameVersion, false, JsonDocument.Parse(MarketJson).RootElement))!;

    private static Station ReadStation() => EddnMarketHandler.ReadStation(JsonDocument.Parse(DockingJson).RootElement)!;

    [Fact]
    public void Un_marche_est_lu_avec_les_symboles_en_minuscules()
    {
        var market = ReadMarket("4.5.0.2");

        Assert.Equal((4373639683, "Triquetrum"), (market.MarketId, market.StationName));
        Assert.Equal(new MarketCommodity("advancedcatalysers", 2347, 2266, 372468, 1), market.Commodities[0]);
        Assert.Equal([true, true, false], market.Commodities.Select(commodity => commodity.IsTraded));
    }

    [Fact]
    public void Seul_le_serveur_de_frontier_donne_un_marche_complet()
    {
        Assert.True(ReadMarket("CAPI-Live-market").IsComplete);
        Assert.False(ReadMarket("4.5.0.2").IsComplete);
    }

    [Fact]
    public void Un_amarrage_donne_la_position_le_type_et_les_plateformes()
    {
        var station = ReadStation();

        Assert.Equal((-102.65625, -197.28125, -173.9375), (station.X, station.Y, station.Z));
        Assert.Equal(("Coriolis", 14.22182, 6), (station.Type, station.DistanceLs, station.LargePads));
        Assert.True(station.FactionAtWar);
        Assert.Equal([StationService.Market, StationService.PowerContact, StationService.Cartographics, StationService.SearchRescue], station.Services);
    }

    [Fact]
    public async Task Carriers_stations_sans_service_suivi_et_releves_du_futur_sont_ecartes()
    {
        var repository = new RecordingRepository();
        var recorder = new MarketRecorder(repository);
        var market = ReadMarket("4.5.0.2");
        var station = ReadStation();

        await recorder.RecordMarket(market, Now);
        await recorder.RecordMarket(market with { MarketId = 3703833856 }, Now);
        await recorder.RecordMarket(market with { ObservedAt = Now.AddHours(1) }, Now);
        await recorder.RecordStation(station, Now);
        await recorder.RecordStation(station with { MarketId = 3716465408 }, Now);
        await recorder.RecordStation(station with { Services = [] }, Now);

        Assert.Equal(["marché 4373639683", "station 4373639683"], repository.Calls);
    }

    [Fact]
    public async Task Un_porte_vaisseaux_de_bastion_n_est_pas_une_base_au_sol()
    {
        var repository = new RecordingRepository();

        await new MarketRecorder(repository).RecordStation(ReadStation() with { Name = "Stronghold Carrier", Type = "CraterOutpost" }, Now);

        Assert.False(GroundStation.Is(repository.LastStation!.Type));
        Assert.True(GroundStation.Is("CraterOutpost"));
    }

    private sealed class RecordingRepository : IStationMarketRepository
    {
        public List<string> Calls { get; } = [];
        public Station? LastStation { get; private set; }

        public Task SaveStation(Station station)
        {
            Calls.Add($"station {station.MarketId}");
            LastStation = station;
            return Task.CompletedTask;
        }

        public Task<bool> SaveMarket(StationMarket market)
        {
            Calls.Add($"marché {market.MarketId}");
            return Task.FromResult(true);
        }
    }
}
