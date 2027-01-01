using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Services;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Recherche de systèmes : demande à Spansh, lecture de sa réponse, recherches enregistrées des deux types.
public sealed class SystemSearchTests
{
    private static SystemSearchCriteria Criteria() => new(
        "Sol", null, 100, ["Independent", "Alliance"], ["War"], [], [], [], new ValueRange(1_000_000_000, null), 3);

    [Fact]
    public void Seuls_les_criteres_remplis_partent_et_l_anciennete_suit_la_date_du_jour()
    {
        var filters = SpanshSystemSearchSource.ToRequest(Criteria(), null, new DateOnly(2027, 1, 1))["filters"]!.AsObject();

        Assert.Equal(["distance", "allegiance", "controlling_minor_faction_state", "population", "updated_at"], filters.Select(filter => filter.Key));
        Assert.Equal("""{"value":["Independent","Alliance"]}""", filters["allegiance"]!.ToJsonString());
        Assert.Equal("""["2026-12-29","2027-01-02"]""", filters["updated_at"]!["value"]!.ToJsonString());
    }

    [Fact]
    public void Les_systemes_sont_ranges_du_plus_proche_du_depart_au_plus_loin()
    {
        using var document = JsonDocument.Parse("""
            {
              "count": 900,
              "reference": [{"name":"A","x":0,"y":0,"z":0},{"name":"B","x":100,"y":0,"z":0}],
              "results": [
                {"id64":"2","name":"Loin","x":80,"y":0,"z":0,"distance":0},
                {"id64":1,"name":"Près","x":3,"y":4,"z":0,"distance":4,"allegiance":"Empire","controlling_minor_faction_state":"None","population":4955645791,
                 "needs_permit":true,"updated_at":"2026-12-31T16:45:45Z"}
              ]
            }
            """);

        var result = SpanshSystemSearchSource.ToResult(document.RootElement, null);

        Assert.Equal(900, result.Total);
        Assert.Equal([("Près", 5.0), ("Loin", 80.0)], result.Systems.Select(system => (system.Name, system.Distance)));
        Assert.Equal(("Empire", "None", 4_955_645_791, true), (result.Systems[0].Allegiance, result.Systems[0].FactionState, result.Systems[0].Population, result.Systems[0].NeedsPermit));
        Assert.Null(result.Systems[1].Allegiance);
    }

    [Fact]
    public void Une_recherche_garde_la_forme_de_son_type()
    {
        var saved = SavedSearch.ForSystem("Systèmes en guerre", Criteria());

        Assert.Equal((SearchType.Systems, "systemes-en-guerre"), (saved.Type, saved.Code));
        var json = SearchCriteriaJson.Write(saved.Criteria);
        var read = Assert.IsType<SystemSearchCriteria>(SearchCriteriaJson.Read(saved.Type, json));
        Assert.Equal((null, 3), (read.Origin, read.MaxAgeDays));
        Assert.Equal(["War"], read.FactionStates);
        // Le type est une colonne, pas un critère.
        Assert.DoesNotContain("type", json);
    }

    [Theory]
    [InlineData("STATIONS", """{"radius":5}""")]
    [InlineData("SYSTEMS", "null")]
    [InlineData("SYSTEMS", """{"radius":"loin"}""")]
    public void Un_type_ou_des_criteres_illisibles_sont_refuses(string type, string criteria)
    {
        using var document = JsonDocument.Parse(criteria);

        Assert.Throws<AppException>(() => SearchCriteriaJson.ReadSent(type, document.RootElement));
    }

    [Fact]
    public void Des_criteres_incomplets_ou_incoherents_sont_refuses()
    {
        Assert.Throws<AppException>(() => (Criteria() with { MaxAgeDays = 0 }).Validate());
        Assert.Throws<AppException>(() => (Criteria() with { Population = new ValueRange(10, 1) }).Validate());
        using var document = JsonDocument.Parse("""{"radius":5}""");
        Assert.Throws<AppException>(() => SearchCriteriaJson.ReadSent("SYSTEMS", document.RootElement).Validate());
    }
}
