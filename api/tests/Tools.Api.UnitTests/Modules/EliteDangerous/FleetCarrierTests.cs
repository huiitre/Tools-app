using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Scheduling;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Spansh;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Règles du fleet carrier, vérifiées sur des valeurs relevées dans le journal des 21 et 22/12/2026.
public sealed class FleetCarrierTests
{
    private const long CarrierId = 3713152768;
    private const long Eototari = 2553081219419;
    private const long SynuefaiQf = 2007259648626;
    private const long SynuefaiQx = 5281198917800;

    private static DateTime At(string value) => DateTime.Parse(value, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

    private static List<CarrierRouteStep> Steps() => new SpanshCarrierRouteReader().Read(Export("fleet-carrier"), "route.json");

    private static byte[] Export(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Modules", "EliteDangerous", "SpanshExports", $"{name}.json"));

    private static readonly FleetCarrier Unknown = new(1, "F1", CarrierId, null, null, null, null, null, null, null, null, null);

    private static CarrierObservation Seen(CarrierFuel? fuel = null, CarrierPosition? position = null, CarrierFinance? finance = null, CarrierStatus? status = null, long carrierId = CarrierId) =>
        new(carrierId, null, null, finance, fuel, status, position, null, null);

    private static CarrierPosition In(CarrierRouteStep step, string at) => new(step.SystemAddress, step.SystemName, step.X, step.Y, step.Z, At(at));

    private static CarrierStatus StatusWithUsedSpace(int used, string at = "2026-12-22T20:00:00Z") =>
        new([], 25000, 25000 - used, 0, 0, "all", false, At(at));

    // Services réellement installés sur ce carrier : 12,85 M affichés en jeu.
    private static readonly List<CarrierService> InstalledServices =
    [
        new("BlackMarket", false, false), new("Captain", true, true), new("Refuel", true, true), new("Repair", true, true),
        new("Rearm", true, true), new("Commodities", true, true), new("VoucherRedemption", false, false),
        new("Exploration", true, true), new("Shipyard", false, false), new("Outfitting", false, false),
        new("CarrierFuel", true, true), new("VistaGenomics", true, true), new("PioneerSupplies", false, false), new("Bartender", false, false),
    ];

    [Fact]
    public void L_entretien_est_celui_affiche_en_jeu()
    {
        Assert.Equal(12_850_000, CarrierUpkeep.Weekly(InstalledServices));
        Assert.Equal(8_650_000, CarrierUpkeep.Weekly(InstalledServices.Select(service => service with { Enabled = false })));
        Assert.Equal(34_950_000, CarrierUpkeep.Weekly(InstalledServices.Select(service => new CarrierService(service.Role, true, true))));
    }

    [Theory]
    [InlineData(498.4649, 5205 - 782, 1000, 81)]
    [InlineData(498.9919, 4423, 919, 81)]
    public void Le_tritium_consomme_est_celui_du_jeu(double distance, int usedSpace, int tank, int expected) =>
        Assert.Equal(expected, TritiumConsumption.For(distance, usedSpace, tank));

    // Carrier du 25/12/2026 : 3 652 t à bord, dont 475 t de tritium.
    [Theory]
    [InlineData(1000, 3652, 0, 6403, 13)]
    [InlineData(1000, 3652, 475, 9500, 19)]
    [InlineData(5, 3652, 0, 0, 0)]
    [InlineData(0, 3652, 0, 0, 0)]
    [InlineData(79, 3652, 0, 500, 1)]
    public void La_distance_maximale_depend_du_reservoir_et_de_la_soute(int tank, int usedSpace, int holdTritium, int distance, int jumps) =>
        Assert.Equal(new CarrierRange(distance, jumps), CarrierRange.Of(tank, usedSpace, holdTritium));

    // Relevés aberrants envoyés à l'API : le calcul se termine quand même.
    [Fact]
    public void Des_valeurs_impossibles_restent_bornees()
    {
        Assert.Equal(CarrierRange.Of(1000, 0), CarrierRange.Of(int.MaxValue, int.MinValue, int.MaxValue));
        Assert.Equal(CarrierRange.Of(1000, 25000, 25000), CarrierRange.Of(1000, int.MaxValue, int.MaxValue));
    }

    [Fact]
    public void La_distance_avec_la_soute_demande_un_tritium_connu()
    {
        CarrierRangeView? RangeWith(CarrierStatus? status) =>
            FleetCarrierView.From(Unknown with { Fuel = new CarrierFuel(1000, false, At("2026-12-25T19:12:15Z")), Status = status }, 6, At("2026-12-25T20:00:00Z")).Range;

        Assert.Null(RangeWith(null));
        Assert.Null(RangeWith(StatusWithUsedSpace(3652))!.WithHold);
        Assert.Null(RangeWith(StatusWithUsedSpace(3652) with { HoldTritium = 0 })!.WithHold);
        Assert.Equal(19, RangeWith(StatusWithUsedSpace(3652) with { HoldTritium = 475 })!.WithHold!.Jumps);
    }

    [Fact]
    public void Un_saut_avance_la_route_et_decompte_le_tritium()
    {
        var steps = Steps();
        var carrier = Unknown
            .Observe(Seen(new CarrierFuel(1000, false, At("2026-12-22T20:55:53Z")), In(steps[0], "2026-12-22T19:30:10Z"), status: StatusWithUsedSpace(4423)))
            .Follow(CarrierRoute.Start(steps, Eototari));
        Assert.Equal(0, carrier.Route!.CurrentIndex);

        carrier = carrier.Observe(Seen(position: In(steps[1], "2026-12-22T21:12:10Z")));

        Assert.Equal(1, carrier.Route!.CurrentIndex);
        Assert.Equal((919, true), (carrier.Fuel!.Tonnes, carrier.Fuel.Estimated));

        // Relevé suivant du jeu : il remplace l'estimation ; le même relevé renvoyé plus tard n'efface pas la suivante.
        carrier = carrier.Observe(Seen(new CarrierFuel(918, false, At("2026-12-22T21:18:23Z"))));
        Assert.Equal((918, false), (carrier.Fuel!.Tonnes, carrier.Fuel.Estimated));
        carrier = carrier.Observe(Seen(position: In(steps[2], "2026-12-22T21:34:10Z")));
        carrier = carrier.Observe(Seen(new CarrierFuel(918, false, At("2026-12-22T21:18:23Z")), In(steps[2], "2026-12-22T21:34:10Z")));
        Assert.Equal((837, true, 2), (carrier.Fuel!.Tonnes, carrier.Fuel.Estimated, carrier.Route!.CurrentIndex));
    }

    [Fact]
    public void Plusieurs_sauts_tools_ferme_sont_rattrapes_et_l_arrivee_vide_la_route()
    {
        var steps = Steps();
        var carrier = Unknown.Observe(Seen(position: In(steps[0], "2026-12-22T19:30:10Z"))).Follow(CarrierRoute.Start(steps, Eototari));

        Assert.Equal(2, carrier.Observe(Seen(position: In(steps[2], "2026-12-22T21:34:10Z"))).Route!.CurrentIndex);
        Assert.Null(carrier.Observe(Seen(position: In(steps[^1], "2026-12-23T10:00:00Z"))).Route);
    }

    [Fact]
    public void Un_systeme_hors_route_ou_un_releve_ancien_ne_change_rien()
    {
        var steps = Steps();
        var carrier = Unknown.Observe(Seen(position: In(steps[1], "2026-12-22T21:12:10Z"), finance: new CarrierFinance(1000, 900, At("2026-12-22T21:00:00Z"))))
            .Follow(CarrierRoute.Start(steps, SynuefaiQf));

        var detour = carrier.Observe(Seen(position: new CarrierPosition(42, "Ailleurs", 0, 0, 0, At("2026-12-22T22:00:00Z"))));
        Assert.Equal(1, detour.Route!.CurrentIndex);

        var late = carrier.Observe(Seen(position: In(steps[2], "2026-12-22T20:00:00Z"), finance: new CarrierFinance(5, 5, At("2026-12-21T00:00:00Z"))));
        Assert.Equal((1, SynuefaiQf, 1000L), (late.Route!.CurrentIndex, late.Position!.SystemAddress, late.Finance!.Balance));
    }

    [Fact]
    public void Une_route_en_boucle_ne_se_termine_pas_au_depart()
    {
        var steps = Steps().Take(3).ToList();
        steps.Add(steps[0]);
        var carrier = Unknown.Observe(Seen(position: In(steps[0], "2026-12-22T19:30:10Z"))).Follow(CarrierRoute.Start(steps, Eototari));

        Assert.Equal(0, carrier.Observe(Seen(position: In(steps[0], "2026-12-22T20:00:00Z"))).Route!.CurrentIndex);
        Assert.Equal(1, carrier.Observe(Seen(position: In(steps[1], "2026-12-22T21:00:00Z"))).Route!.CurrentIndex);
        Assert.Equal(2, carrier.Route!.ArriveAt(SynuefaiQx).CurrentIndex);
    }

    [Fact]
    public void Un_nouveau_carrier_repart_de_zero_un_ancien_est_ignore()
    {
        var carrier = Unknown.Observe(Seen(finance: new CarrierFinance(1000, 900, At("2026-12-22T21:00:00Z"))));

        var replaced = carrier.Observe(Seen(new CarrierFuel(500, false, At("2026-12-23T10:00:00Z")), carrierId: 7));
        Assert.Equal((7L, true, 500), (replaced.CarrierId, replaced.Finance is null, replaced.Fuel!.Tonnes));
        Assert.Same(carrier, carrier.Observe(Seen(new CarrierFuel(500, false, At("2026-01-01T10:00:00Z")), carrierId: 7)));
    }

    [Fact]
    public void Le_solde_baisse_chaque_jeudi_a_7_h_utc()
    {
        var finance = new CarrierFinance(1_000_179_145, 948_791_145, At("2026-12-22T22:51:40Z"));

        var before = BalanceProjection.Create(finance, 12_850_000, 6, At("2026-12-24T06:59:00Z"));
        Assert.Equal((1_000_179_145, 77, false), (before.EstimatedBalance, before.WeeksCovered, before.BelowThreshold));
        Assert.Equal(At("2026-12-24T07:00:00Z"), before.NextChargeAt);

        var after = BalanceProjection.Create(finance, 12_850_000, 6, At("2027-01-07T07:00:01Z"));
        Assert.Equal((1_000_179_145 - 3 * 12_850_000, 74), (after.EstimatedBalance, after.WeeksCovered));
        // Les dates annoncées ne bougent pas avec le temps qui passe.
        Assert.Equal((before.ThresholdReachedAt, before.EmptyAt), (after.ThresholdReachedAt, after.EmptyAt));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(4, null)]
    [InlineData(5, "1 mois")]
    [InlineData(11, "2 mois et demi")]
    [InlineData(25, "5 mois et demi")]
    [InlineData(26, "6 mois")]
    [InlineData(51, "11 mois et demi")]
    [InlineData(52, "1 an")]
    [InlineData(76, "1 an et 5 mois")]
    [InlineData(104, "2 ans")]
    public void Les_semaines_se_lisent_en_mois_et_annees(int weeks, string? expected) =>
        Assert.Equal(expected, UpkeepDuration.Describe(weeks));

    [Fact]
    public void La_date_du_seuil_est_le_premier_prelevement_qui_passe_dessous()
    {
        var finance = new CarrierFinance(27 * 10, 0, At("2026-12-22T00:00:00Z"));
        var projection = BalanceProjection.Create(finance, 10, 6, At("2026-12-22T00:00:00Z"));
        Assert.Equal((27, 26, false), (projection.WeeksCovered, projection.ThresholdWeeks, projection.BelowThreshold));

        var reached = projection.ThresholdReachedAt!.Value;
        Assert.False(BalanceProjection.Create(finance, 10, 6, reached.AddMinutes(-1)).BelowThreshold);
        Assert.True(BalanceProjection.Create(finance, 10, 6, reached).BelowThreshold);
        Assert.True(BalanceProjection.Create(finance, 10, 6, projection.EmptyAt!.Value.AddMinutes(-1)).EstimatedBalance >= 0);
        Assert.True(BalanceProjection.Create(finance, 10, 6, projection.EmptyAt!.Value).EstimatedBalance < 0);
    }

    [Fact]
    public void Le_tritium_de_la_route_s_arrete_quand_le_reservoir_est_a_sec()
    {
        var route = CarrierRoute.Start(Steps(), Eototari);
        var carrier = Unknown with { Route = route, Fuel = new CarrierFuel(200, false, At("2026-12-22T20:55:53Z")), Status = StatusWithUsedSpace(4423) };

        var steps = FleetCarrierView.From(carrier, 6, At("2026-12-22T21:00:00Z")).Route!.Steps;

        Assert.Null(steps[0].Tritium);
        Assert.True(steps[1].Tritium!.Sufficient);
        Assert.True(steps[2].Tritium!.Sufficient);
        Assert.False(steps[3].Tritium!.Sufficient);
        Assert.Null(steps[3].Tritium!.Remaining);
        Assert.False(steps[^1].Tritium!.Sufficient);
    }

    // Départ, relais, étape sortie deux fois par Spansh, arrivée.
    [Fact]
    public void Une_etape_intermediaire_n_est_comptee_qu_une_fois()
    {
        using var document = System.Text.Json.JsonDocument.Parse("""
            { "jumps": [
              { "id64": 1, "name": "A", "distance": 0, "fuel_used": 0, "is_desired_destination": 1 },
              { "id64": 2, "name": "B", "distance": 500, "fuel_used": 85 },
              { "id64": 3, "name": "C", "distance": 200, "fuel_used": 36, "is_desired_destination": 1 },
              { "id64": 3, "name": "C", "distance": 0, "fuel_used": 0, "must_restock": 1, "restock_amount": 240, "is_desired_destination": 1 },
              { "id64": 4, "name": "D", "distance": 100, "fuel_used": 20, "is_desired_destination": 1 }
            ] }
            """);

        var planned = SpanshCarrierRoutePlanner.ToRoute(document.RootElement);

        Assert.Equal(["A", "B", "C", "D"], planned.Steps.Select(step => step.SystemName));
        Assert.Equal([true, false, true, true], planned.Steps.Select(step => step.IsStop));
        Assert.True(planned.Steps[2].MustRestock);
        Assert.Equal((3, 800d, 141, 240), (planned.Jumps, planned.DistanceLy, planned.TritiumUsed, planned.TritiumToBuy));
    }

    [Fact]
    public void Un_calcul_demande_un_carrier_deja_lu_et_part_de_sa_position()
    {
        var read = Unknown with { Fuel = new CarrierFuel(1000, false, At("2026-12-25T19:12:15Z")), Status = StatusWithUsedSpace(6020) with { HoldTritium = 2843 } };
        Assert.Equal("FLEET_CARRIER_NEVER_READ", Assert.ThrowsAny<AppException>(() => CarrierRoutePlan.For(Unknown, "Sol", ["Colonia"])).Code);
        Assert.Equal("FLEET_CARRIER_PLAN_INVALID", Assert.ThrowsAny<AppException>(() => CarrierRoutePlan.For(read, "Sol", [" "])).Code);
        Assert.Equal("FLEET_CARRIER_PLAN_INVALID", Assert.ThrowsAny<AppException>(() => CarrierRoutePlan.For(read, null, ["Colonia"])).Code);

        var here = read with { Position = In(Steps()[0], "2026-12-22T19:30:10Z") };
        var plan = CarrierRoutePlan.For(here, " ", ["Sol ", "", "Colonia"]);
        Assert.Equal((here.Position!.SystemName, 1000, 6020, 2843), (plan.Source, plan.Tank, plan.UsedSpace, plan.HoldTritium));
        Assert.Equal(["Sol", "Colonia"], plan.Destinations);
    }

    [Fact]
    public void Le_tritium_de_la_soute_refait_le_reservoir_en_route()
    {
        var route = CarrierRoute.Start(Steps(), Eototari);

        var later = TritiumProjection.Along(route, 200, 4423, 500);
        Assert.Equal((0, true), (later[1].FromHold, later[1].Sufficient));
        Assert.Equal((500, true), (later[2].FromHold, later[2].Sufficient));

        // Prochain saut : signalé insuffisant tant que le plein n'est pas fait, la suite reste chiffrée.
        var now = TritiumProjection.Along(route, 10, 4423, 500);
        Assert.Equal((500, false), (now[0].FromHold, now[0].Sufficient));
        Assert.True(now[1].Sufficient);
    }

    [Theory]
    [InlineData("neutron")]
    [InlineData("riches")]
    public void Un_autre_itineraire_spansh_est_refuse(string name)
    {
        var error = Assert.ThrowsAny<AppException>(() => new SpanshCarrierRouteReader().Read(Export(name), "route.json"));
        Assert.Equal("FLEET_CARRIER_ROUTE_INVALID", error.Code);
    }

    [Theory]
    [InlineData("2026-12-23T12:00:00Z", "2026-12-24T11:00:00Z")]
    [InlineData("2026-12-24T11:00:00Z", "2026-12-31T11:00:00Z")]
    [InlineData("2026-07-01T12:00:00Z", "2026-07-02T10:00:00Z")]
    public void L_alerte_part_le_jeudi_a_midi_a_paris(string now, string expected) =>
        Assert.Equal(At(expected), CarrierBalanceSchedulerService.NextRun(At(now)));
}
