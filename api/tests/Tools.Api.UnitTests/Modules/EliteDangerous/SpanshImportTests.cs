using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Markets.Application.Services;
using Tools.Api.Modules.EliteDangerous.Markets.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Forme relevée dans l'export de Spansh le 31/12/2026.
public sealed class SpanshImportTests
{
    private const string SystemJson = """
        {"id64":2456727,"name":"HD 219286","coords":{"x":-2373.7,"y":-27.2,"z":-926.2},"population":232952,"government":"Corporate",
         "powerState":"Unoccupied","powers":["Pranav Antal"],"powerConflictProgress":[{"power":"Pranav Antal","progress":0.25}],
         "timestamps":{"factions":"2026-12-20T23:03:30Z","powerState":"2026-12-20T06:32:56Z"},
         "stations":[{"name":"X7Z-B0N","id":3703833856,"updateTime":"2026-12-30T03:55:54Z","type":"Drake-Class Carrier",
           "market":{"commodities":[],"updateTime":"2026-12-30T03:55:54Z"}}],
         "bodies":[{"name":"HD 219286 1"},{"name":"HD 219286 2","stations":[
           {"name":"Slonczewski Horizons","id":4332007939,"updateTime":"2026-01-21T03:55:54Z","distanceToArrival":1243.9,
            "type":"Planetary Outpost","landingPads":{"large":0,"medium":1,"small":3},"services":["Dock","Powerplay","Vista Genomics","Search and Rescue"],
            "market":{"updateTime":"2026-01-20T03:55:54Z","commodities":[
              {"name":"Advanced Medicines","symbol":"AdvancedMedicines","demand":1933,"supply":0,"buyPrice":0,"sellPrice":1920}]}},
           {"name":"Sans marché","id":4332007940,"updateTime":"2026-01-21T03:55:54Z","type":"Settlement","services":["Dock"]},
           {"name":"Contact seul","id":4332007941,"updateTime":"2026-01-21T03:55:54Z","type":"Settlement","controllingFactionState":"Civil War","services":["Powerplay"]}]}]}
        """;

    private static readonly DateTime Now = new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

    private static PopulatedSystem ReadSystem() => SpanshSystemReader.Read(
        JsonSerializer.Deserialize<SpanshSystem>(SystemJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!);

    [Fact]
    public void Un_systeme_est_traduit_dans_les_termes_du_jeu()
    {
        var system = ReadSystem();

        Assert.Equal(("Unoccupied", 0.25), (system.Powerplay!.State, system.Powerplay.ConflictProgress["Pranav Antal"]));
        Assert.Equal(new DateTime(2026, 12, 20, 6, 32, 56, DateTimeKind.Utc), system.Powerplay.ObservedAt);
        Assert.Equal([false, false, true], system.Stations.Select(station => station.FactionAtWar));
        Assert.False(system.Powerplay.Anarchy);
        Assert.Equal([3703833856, 4332007939, 4332007941], system.Stations.Select(station => station.MarketId));
        Assert.Equal(("CraterOutpost", 1243.9, 3), (system.Stations[1].Type, system.Stations[1].DistanceLs, system.Stations[1].SmallPads));
        Assert.Equal([null, "HD 219286 2", "HD 219286 2"], system.Stations.Select(station => station.BodyName));
        Assert.Equal([StationService.PowerContact, StationService.VistaGenomics, StationService.SearchRescue, StationService.Market], system.Stations[1].Services);
        Assert.Equal([3703833856, 4332007939], system.Markets.Select(market => market.MarketId));
        Assert.Equal(new DateTime(2026, 1, 20, 3, 55, 54, DateTimeKind.Utc), system.Markets[1].ObservedAt);
        Assert.Equal(new MarketCommodity("advancedmedicines", 0, 1920, 0, 1933), system.Markets[1].Commodities.Single());
    }

    [Fact]
    public async Task Sans_limite_tout_est_enregistre_sauf_les_carriers()
    {
        var result = await Importer(alreadyNewer: false).Import(ReadSystem(), oldest: null, Now);

        Assert.Equal(new SystemImportResult(PowerplaySaved: 1, MarketsSaved: 1, Skipped: 0), result);
    }

    [Fact]
    public async Task Un_releve_trop_vieux_est_ignore()
    {
        var result = await Importer(alreadyNewer: false).Import(ReadSystem(), oldest: Now.AddDays(-30), Now);

        Assert.Equal(new SystemImportResult(PowerplaySaved: 1, MarketsSaved: 0, Skipped: 1), result);
    }

    [Fact]
    public async Task Un_releve_plus_recent_en_base_compte_comme_ignore()
    {
        var result = await Importer(alreadyNewer: true).Import(ReadSystem(), oldest: null, Now);

        Assert.Equal(new SystemImportResult(PowerplaySaved: 0, MarketsSaved: 0, Skipped: 2), result);
    }

    [Fact]
    public void Le_temps_restant_suit_la_part_lue()
    {
        var import = new SpanshImport(1, Now, "Test", 0, SpanshImportStatus.Running, null, 0.25, 0, 0, 0);

        Assert.Equal(TimeSpan.FromMinutes(30), import.Remaining(Now.AddMinutes(10)));
        Assert.Null((import with { Progress = 0 }).Remaining(Now.AddMinutes(10)));
        Assert.Null((import with { Status = SpanshImportStatus.Cancelled }).Remaining(Now.AddMinutes(10)));
    }

    private static SystemImporter Importer(bool alreadyNewer) => new(
        new PowerplayRecorder(new PowerplayRepository(!alreadyNewer)), new MarketRecorder(new MarketRepository(!alreadyNewer)));

    private sealed class PowerplayRepository(bool saves) : ISystemPowerplayRepository
    {
        public Task<bool> Save(SystemPowerplay powerplay) => Task.FromResult(saves);
        public Task<bool> SaveIfKnown(SystemPowerplay powerplay) => Task.FromResult(saves);
        public Task<int> DeleteDailyBefore(DateOnly day) => Task.FromResult(0);
    }

    private sealed class MarketRepository(bool saves) : IStationMarketRepository
    {
        public Task SaveStation(Station station) => Task.CompletedTask;
        public Task<bool> SaveMarket(StationMarket market) => Task.FromResult(saves);
    }
}
