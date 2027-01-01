using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Recherche de corps célestes : demande à Spansh, lecture de sa réponse, itinéraire et recherches enregistrées.
public sealed class BodySearchTests
{
    private static readonly ValueRange None = new(null, null);

    private static BodySearchCriteria Criteria(string? destination = null) => new(
        "Sol", destination, 400, ["High metal content world"], [], [],
        new ValueRange(165, 200), new ValueRange(null, 0.4), None, None, 2, null, new DateOnly(2021, 5, 19));

    [Fact]
    public void Seuls_les_criteres_remplis_partent_avec_leurs_deux_bornes()
    {
        var request = SpanshBodySearchSource.ToRequest(Criteria(), null);

        var filters = request["filters"]!.AsObject();
        Assert.Equal(["distance", "subtype", "surface_temperature", "gravity", "signals", "updated_at"], filters.Select(filter => filter.Key));
        Assert.Equal("""{"comparison":"<=>","value":[0,0.4]}""", filters["gravity"]!.ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        Assert.Equal("2021-05-19", filters["updated_at"]!["value"]![1]!.GetValue<string>());
        Assert.Equal("Sol", request["reference_system"]!.GetValue<string>());
    }

    [Fact]
    public void Le_depart_est_un_nom_une_position_ou_un_trajet()
    {
        var position = new GalaxyPosition(1, 2, 3);

        var fromPosition = SpanshBodySearchSource.ToRequest(Criteria(), position);
        Assert.Equal(2, fromPosition["reference_coords"]!["y"]!.GetValue<double>());
        Assert.Null(fromPosition["reference_system"]);

        var alongRoute = SpanshBodySearchSource.ToRequest(Criteria("Colonia"), position);
        Assert.Equal("Colonia", alongRoute["reference_route"]!["destination"]!.GetValue<string>());
        Assert.Null(alongRoute["reference_coords"]);
    }

    [Fact]
    public void Les_astres_sont_groupes_par_systeme_du_plus_proche_du_depart_au_plus_loin()
    {
        using var document = JsonDocument.Parse("""
            {
              "count": 900,
              "reference": [{"name":"A","x":0,"y":0,"z":0},{"name":"B","x":100,"y":0,"z":0}],
              "results": [
                {"system_id64":"2","system_name":"Loin","system_x":80,"system_y":0,"system_z":0,"distance":0,"body_id":4,"name":"Loin 4","distance_to_arrival":10},
                {"system_id64":1,"system_name":"Près","system_x":3,"system_y":4,"system_z":0,"distance":4,"body_id":9,"name":"Près 9","distance_to_arrival":500,
                 "signals":[{"name":"Biological","count":3},{"name":"Geological","count":2}],"updated_at":"2019-04-23T21:16:34Z"},
                {"system_id64":1,"system_name":"Près","system_x":3,"system_y":4,"system_z":0,"distance":4,"body_id":2,"name":"Près 2","distance_to_arrival":20}
              ]
            }
            """);

        var result = SpanshBodySearchSource.ToResult(document.RootElement, null);

        Assert.Equal((900, 3), (result.Total, result.BodyCount));
        Assert.Equal([("Près", 5.0), ("Loin", 80.0)], result.Systems.Select(system => (system.Name, system.Distance)));
        Assert.Equal([2, 9], result.Systems[0].Bodies.Select(body => body.BodyId));
        Assert.Equal(3, result.Systems[0].Bodies[1].BiologicalSignals);
        Assert.Equal(new DateTime(2019, 4, 23, 21, 16, 34, DateTimeKind.Utc), result.Systems[0].Bodies[1].UpdatedAt);
    }

    [Fact]
    public void L_itineraire_replace_les_planetes_choisies_dans_leur_systeme()
    {
        var route = new BodyRoute("Départ", null, 88, [new RouteSystem(524648777587, "Eafots DC-C d13-15", 300.5,
            [new RouteBody(7, "Eafots DC-C d13-15 A 4", "High metal content world", "Thin Ammonia", 1451, 11652, 50492)])]);
        using var document = JsonDocument.Parse("""
            {"system_jumps":[
              {"id64":1,"system":"Départ","jumps":0,"distance":0},
              {"id64":"524648777587","system":"Eafots DC-C d13-15","jumps":4,"distance":300.5}
            ]}
            """);

        var data = JsonDocument.Parse(SpanshBodyRoutePlanner.ToRouteData(document.RootElement, route)).RootElement;

        Assert.Equal(ItineraryType.Exobiology, data.GetProperty("type").GetString());
        Assert.Equal(0, data.GetProperty("result")[0].GetProperty("bodies").GetArrayLength());
        // Identifiant complet de l'astre, tel que Spansh le donne.
        Assert.Equal(252202103781525363, data.GetProperty("result")[1].GetProperty("bodies")[0].GetProperty("id64").GetInt64());
        Assert.Equal(4, data.GetProperty("result")[1].GetProperty("jumps").GetInt32());
    }

    [Fact]
    public void Depart_et_arrivee_ne_sont_pas_des_etapes_a_ordonner()
    {
        var route = new BodyRoute("sol", "Colonia", 50, [new RouteSystem(1, "Sol", 0, []), new RouteSystem(2, "Milieu", 50, []), new RouteSystem(3, "Colonia", 90, [])]);

        Assert.Equal(["Milieu"], route.StopsBetween);
        Assert.Throws<AppException>(() => new BodyRoute("Sol", null, 50, [new RouteSystem(1, "Sol", 0, [])]).Validate());
    }

    [Fact]
    public void Un_depart_inconnu_laisse_la_place_au_systeme_choisi_le_plus_proche()
    {
        var route = new BodyRoute("Jamais publié", null, 50, [new RouteSystem(1, "Loin", 80, []), new RouteSystem(2, "Près", 12, [])]).FromNearestSystem();

        Assert.Equal(("Près", true), (route.Source, route.LeadsSomewhere));
        Assert.Equal(["Loin"], route.StopsBetween);
        Assert.False(new BodyRoute("Jamais publié", null, 50, [new RouteSystem(2, "Près", 12, [])]).FromNearestSystem().LeadsSomewhere);
    }

    [Fact]
    public void Une_recherche_systeme_a_un_code_fixe_et_ne_garde_pas_le_depart()
    {
        var system = SavedSearch.ForSystem(" Géantes à eau, n°2 ", Criteria("Colonia"));

        Assert.Equal(("geantes-a-eau-n-2", null), (system.Code, system.UserId));
        var shared = Assert.IsType<BodySearchCriteria>(system.Criteria);
        Assert.Equal((null, null), (shared.Origin, shared.Destination));

        var own = SavedSearch.ForUser(12, "Mienne", Criteria("Colonia"));
        Assert.Equal((null, "Colonia"), (own.Code, Assert.IsType<BodySearchCriteria>(own.Criteria).Destination));
    }

    [Fact]
    public void Des_criteres_incoherents_sont_refuses()
    {
        Assert.Throws<AppException>(() => (Criteria() with { Radius = 0 }).Validate());
        Assert.Throws<AppException>(() => (Criteria() with { Temperature = new ValueRange(300, 100) }).Validate());
        Assert.Throws<AppException>(() => (Criteria() with { Gravity = new ValueRange(-1, null) }).Validate());
    }
}
