using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Outfitting.Application.Services;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure.Spansh;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous.Outfitting;

// Où acheter des modules : choix des stations, demande à Spansh et lecture de sa réponse.
public sealed class ModuleSellerTests
{
    private static readonly GalacticPosition Here = new(1, 2, 3);
    private static readonly SoughtModule Scoop = new("int_fuelscoop_size4_class5", ["Fuel Scoop"], 4, "A");
    private static readonly SoughtModule Hull = new("int_hullreinforcement_size1_class2", ["Hull Reinforcement Package"], 1, "D");
    private static readonly SoughtModule Cannon = new("hpt_slugshot_gimbal_large", ["Fragment Cannon", "Double Screaming Fragment Cannon"], 3, "C");

    private static readonly SoughtShip Miner = new("lakonminer", "Type-11 Prospector");

    private const long PermitSystem = 7;

    private static OutfittingStation Station(string name, double distance, params SoughtItem[] sold) =>
        new(name, "Système", 1, distance, 100, "L", null, sold.Select(item => item.Symbol).ToHashSet());

    private static OutfittingStation Closed(string name, double distance, params SoughtItem[] sold) =>
        Station(name, distance, sold) with { SystemId = PermitSystem };

    private static ModuleSellerFinder Finder(FakeSource source) => new(source, new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public async Task Les_stations_qui_vendent_tout_suffisent()
    {
        var source = new FakeSource(Station("Proche", 1, Scoop), Station("Loin", 9, Scoop, Hull), Station("Complète", 5, Scoop, Hull));

        var found = await Finder(source).Find([Scoop, Hull], Here, false, CancellationToken.None);

        Assert.Equal(["Complète", "Loin"], found.Stations.Select(station => station.Station));
        Assert.Equal(1, source.Calls);
    }

    [Fact]
    public async Task Sinon_la_plus_proche_de_chaque_module_une_seule_fois_avec_ce_qu_elle_vend()
    {
        var source = new FakeSource(Station("Deux", 3, Scoop, Hull), Station("Canon", 2, Cannon), Station("Canon loin", 8, Cannon));

        var found = await Finder(source).Find([Scoop, Hull, Cannon], Here, false, CancellationToken.None);

        Assert.Equal(["Canon", "Deux"], found.Stations.Select(station => station.Station));
        Assert.Equal([Cannon.Symbol], found.Stations[0].Modules);
        Assert.Equal([Scoop.Symbol, Hull.Symbol], found.Stations[1].Modules);
        Assert.Equal([Cannon.Symbol], found.Ambiguous);
    }

    [Theory]
    [InlineData(51, new[] { "Deux", "Canon" })]
    [InlineData(52, new[] { "Une", "Deux", "Canon" })]
    public async Task Une_station_est_retiree_si_une_autre_a_peine_plus_loin_vend_plus(double distance, string[] expected)
    {
        var source = new FakeSource(Station("Une", 1, Scoop), Station("Deux", distance, Scoop, Hull), Station("Canon", 900, Cannon));

        var found = await Finder(source).Find([Scoop, Hull, Cannon], Here, false, CancellationToken.None);

        Assert.Equal(expected, found.Stations.Select(station => station.Station));
    }

    [Fact]
    public async Task Une_station_qui_n_a_que_l_autre_monture_est_ecartee()
    {
        var source = new FakeSource(Station("Fixe", 1)) { Unchecked = true };

        Assert.Empty((await Finder(source).Find([Cannon], Here, false, CancellationToken.None)).Stations);
        Assert.Equal(2, source.Calls);
    }

    [Fact]
    public async Task La_page_suivante_est_lue_tant_que_le_bon_module_n_y_est_pas()
    {
        var source = new FakeSource(Station("Fixe", 1), Station("Cardan", 9, Cannon)) { Unchecked = true, PageSize = 1 };

        var found = await Finder(source).Find([Cannon], Here, false, CancellationToken.None);

        Assert.Equal("Cardan", Assert.Single(found.Stations).Station);
        Assert.Equal(2, source.Calls);
    }

    [Fact]
    public async Task La_reponse_est_gardee_sauf_rafraichissement_ou_panne()
    {
        var source = new FakeSource(Station("Une", 1, Scoop, Hull)) { Down = true };
        var finder = Finder(source);
        await Assert.ThrowsAsync<GalaxySourceUnavailableException>(() => finder.Find([Scoop, Hull], Here, false, CancellationToken.None));

        source.Down = false;
        await finder.Find([Scoop, Hull], Here, false, CancellationToken.None);
        await finder.Find([Hull, Scoop], new GalacticPosition(1, 2, 3), false, CancellationToken.None);
        Assert.Equal(2, source.Calls);

        await finder.Find([Scoop, Hull], Here, true, CancellationToken.None);
        Assert.Equal(3, source.Calls);
    }

    [Fact]
    public async Task Le_vaisseau_cherche_doit_aussi_etre_vendu()
    {
        var source = new FakeSource(Station("Sans vaisseau", 1, Scoop), Station("Avec", 9, Scoop, Miner));

        var station = Assert.Single((await Finder(source).Find([Scoop, Miner], Here, false, CancellationToken.None)).Stations);

        Assert.Equal("Avec", station.Station);
        Assert.Equal([Scoop.Symbol, Miner.Symbol], station.Modules);
    }

    [Fact]
    public async Task Une_station_a_permis_est_signalee_et_ne_remplace_pas_une_station_ouverte()
    {
        var source = new FakeSource(Closed("Fermée", 1, Scoop, Hull), Station("Ouverte", 5, Scoop, Hull), Closed("Plus loin", 9, Scoop, Hull)) { PageSize = 1 };

        var found = await Finder(source).Find([Scoop, Hull], Here, false, CancellationToken.None);

        Assert.Equal([("Fermée", true), ("Ouverte", false)], found.Stations.Take(2).Select(station => (station.Station, station.NeedsPermit)));
    }

    [Fact]
    public async Task Si_seule_une_station_a_permis_vend_tout_les_stations_ouvertes_sont_donnees_aussi()
    {
        var source = new FakeSource(Closed("Fermée", 1, Scoop, Hull), Station("Une", 5, Scoop), Station("Deux", 6, Hull));

        var found = await Finder(source).Find([Scoop, Hull], Here, false, CancellationToken.None);

        Assert.Equal(["Fermée", "Une", "Deux"], found.Stations.Select(station => station.Station));
    }

    [Fact]
    public void Le_vaisseau_se_demande_en_liste_et_les_fleet_carriers_seulement_si_voulus()
    {
        var filters = SpanshModuleSellerSource.ToRequest([Miner], Here, 0, true)["filters"]!;

        Assert.Equal("""[{"name":["Type-11 Prospector"]}]""", filters["ships"]!.ToJsonString());
        Assert.Null(filters["modules"]);
        Assert.Null(filters["type"]);
        Assert.NotNull(SpanshModuleSellerSource.ToRequest([Scoop], Here, 0, false)["filters"]!["type"]);
    }

    [Fact]
    public void La_demande_porte_tous_les_noms_du_module_et_ceux_propres_a_Spansh()
    {
        var hangar = new SoughtModule("int_fighterbay_size5_class1", ["Vessel Hangar"], 5, "D");
        var filters = SpanshModuleSellerSource.ToRequest([Cannon, hangar], Here, 0, false)["filters"]!["modules"]!;

        Assert.Equal("""{"name":["Fragment Cannon","Double Screaming Fragment Cannon"],"class":["3"],"rating":["C"]}""", filters[0]!.ToJsonString());
        Assert.Equal("""{"name":["Vessel Hangar","Fighter Hangar"],"class":["5"]}""", filters[1]!.ToJsonString());
    }

    [Fact]
    public void Une_station_est_lue_avec_ses_modules_en_minuscules()
    {
        using var document = JsonDocument.Parse("""
            {"results":[{"name":"Magnus Gateway","system_name":"EZ Aquarii","system_id64":10477373803,"distance":11.1,"distance_to_arrival":387.4,"large_pads":0,"medium_pads":1,"small_pads":4,
              "outfitting_updated_at":"2026-12-30T07:42:08Z","modules":[{"ed_symbol":"Int_FuelScoop_Size4_Class5"}],"ships":[{"symbol":"LakonMiner"}]},
             {"name":"Vide","system_name":"Sol"}]}
            """);

        var stations = SpanshModuleSellerSource.ToStations(document.RootElement);

        Assert.Equal(new DateTimeOffset(2026, 12, 30, 7, 42, 8, TimeSpan.Zero), stations[0].ReadAt);
        Assert.Equal(10477373803, stations[0].SystemId);
        Assert.Contains(Scoop.Symbol, stations[0].Symbols);
        Assert.Contains(Miner.Symbol, stations[0].Symbols);
        Assert.Equal(["M", ""], stations.Select(station => station.Pad));
        Assert.Null(stations[1].ReadAt);
        Assert.Empty(stations[1].Symbols);
    }

    // Unchecked : rend des stations sans le module, comme Spansh quand la monture diffère.
    private sealed class FakeSource(params OutfittingStation[] stations) : IModuleSellerSource
    {
        private int calls;

        public int Calls => calls;
        public bool Down { get; set; }
        public bool Unchecked { get; init; }
        public int PageSize { get; init; } = 20;

        public Task<IReadOnlySet<long>> FindPermitSystems(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<long>>(new HashSet<long> { PermitSystem });

        public Task<List<OutfittingStation>> FindNearest(IReadOnlyList<SoughtItem> items, GalacticPosition from, int page, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref calls);
            if (Down) throw new GalaxySourceUnavailableException("spansh", "panne");
            return Task.FromResult(stations.Where(station => Unchecked || items.All(item => station.Symbols.Contains(item.Symbol)))
                .Skip(page * PageSize).Take(PageSize).ToList());
        }
    }
}
