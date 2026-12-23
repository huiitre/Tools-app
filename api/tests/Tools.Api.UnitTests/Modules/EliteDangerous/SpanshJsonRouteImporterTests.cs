using System.Text;
using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure.Spansh;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class SpanshJsonRouteImporterTests
{
    private static readonly SpanshJsonRouteImporter Importer = new();

    // Extrait d'un export réel de l'itinéraire touristique Spansh (recherche de corps, 12/12/2026).
    private const string TouristRoute = """
        {
          "job": "65312A60-F5DC-11F1-83AC-FDC234B760A8",
          "parameters": {
            "final_destination": null,
            "guid": "B36C2532-F5DB-11F1-AA8E-950957CAA0CD",
            "loop": 0,
            "range": "88",
            "source": { "id64": 1998132940522, "name": "Eafots WG-B c27-7", "x": -5898.875, "y": 82.3125, "z": -5018.15625 }
          },
          "result": {
            "job": "65312A60-F5DC-11F1-83AC-FDC234B760A8",
            "limited": true,
            "range": 88,
            "search": "B36C2532-F5DB-11F1-AA8E-950957CAA0CD",
            "source_system": "Eafots WG-B c27-7",
            "system_jumps": [
              { "bodies": null, "distance": 0, "id64": "1998132940522", "jumps": 0, "system": "Eafots WG-B c27-7", "x": -5898.875, "y": 82.3125, "z": -5018.15625 },
              {
                "bodies": [ { "distance_to_arrival": 1064.672371, "edsm_id": null, "id64": 216173306762512243, "name": "Eafots JN-B d13-15 A 4" } ],
                "distance": 43.37, "id64": "524648728435", "jumps": 1, "system": "Eafots JN-B d13-15", "x": -5878.03125, "y": 107.75, "z": -5046.4375
              }
            ]
          },
          "state": "completed",
          "status": "ok"
        }
        """;

    // Exports réels du 22 et du 23/12/2026, sans leurs paramètres personnels.
    private static byte[] Export(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Modules", "EliteDangerous", "SpanshExports", $"{name}.json"));

    private static JsonElement Steps(string routeData)
    {
        using var document = JsonDocument.Parse(routeData);
        return document.RootElement.GetProperty("result").Clone();
    }

    [Theory]
    [InlineData("riches", ItineraryType.Exploration)]
    [InlineData("exobiology", ItineraryType.Exobiology)]
    [InlineData("neutron", ItineraryType.Travel)]
    [InlineData("exact-plotter", ItineraryType.Travel)]
    [InlineData("tourist", ItineraryType.Travel)]
    [InlineData("colonisation", ItineraryType.Travel)]
    [InlineData("trade", ItineraryType.Trade)]
    [InlineData("engineers", ItineraryType.Engineers)]
    public void Each_spansh_page_gives_its_type_and_named_steps(string export, string type)
    {
        var route = Assert.Single(Importer.Parse(Export(export), $"{export}.json"));

        Assert.Equal(type, route.Type);
        Assert.All(Steps(route.RouteData).EnumerateArray(), step =>
        {
            Assert.NotEqual("", step.GetProperty("name").GetString());
            Assert.NotEqual(0, step.GetProperty("id64").GetInt64());
        });
    }

    [Fact]
    public void A_route_exported_by_tools_can_be_imported_again()
    {
        var route = Assert.Single(Importer.Parse(Export("trade"), "trade.json"));

        Assert.Equal(route, Assert.Single(Importer.Parse(Encoding.UTF8.GetBytes(route.RouteData), "itinerary.json")));
    }

    [Fact]
    public void Text_identifiers_of_a_road_to_riches_become_numbers()
    {
        var route = Assert.Single(Importer.Parse(Export("riches"), "riches.json"));
        var target = Steps(route.RouteData)[1];

        Assert.Equal(3382051803826, target.GetProperty("id64").GetInt64());
        Assert.Equal(612492931374191282, target.GetProperty("bodies")[0].GetProperty("id64").GetInt64());
        Assert.Equal(662754, target.GetProperty("bodies")[0].GetProperty("estimated_mapping_value").GetInt32());
    }

    [Fact]
    public void A_neutron_route_has_one_step_per_jump()
    {
        var steps = Steps(Assert.Single(Importer.Parse(Export("neutron"), "neutron.json")).RouteData);

        Assert.Equal(20, steps.GetArrayLength());
        Assert.Equal("Outorst GK-R d4-4", steps[3].GetProperty("name").GetString());
        Assert.True(steps[3].GetProperty("travel").GetProperty("neutron").GetBoolean());
        // Cible à atteindre après la surcharge : absente des étapes affichées par Spansh.
        Assert.Equal("Hegeia KP-E c25-5", steps[5].GetProperty("name").GetString());
        Assert.False(steps[5].GetProperty("travel").GetProperty("neutron").GetBoolean());
    }

    [Fact]
    public void A_trade_step_sells_what_was_bought_at_the_previous_station()
    {
        var steps = Steps(Assert.Single(Importer.Parse(Export("trade"), "trade.json")).RouteData);

        Assert.Equal(5, steps.GetArrayLength());

        var start = steps[0].GetProperty("trade");
        Assert.Equal("Jameson Memorial", start.GetProperty("station").GetString());
        Assert.Equal(0, start.GetProperty("sell").GetArrayLength());
        Assert.Equal("Consumer Technology", start.GetProperty("buy")[0].GetProperty("name").GetString());
        Assert.Equal(5342, start.GetProperty("buy")[0].GetProperty("price").GetInt64());

        var second = steps[1].GetProperty("trade");
        Assert.Equal("Quetelet Enterprise", second.GetProperty("station").GetString());
        Assert.Equal("Consumer Technology", second.GetProperty("sell")[0].GetProperty("name").GetString());
        Assert.Equal(7439, second.GetProperty("sell")[0].GetProperty("price").GetInt64());
        Assert.Equal(200, second.GetProperty("sell")[0].GetProperty("amount").GetInt64());
        Assert.Equal(419400, second.GetProperty("profit").GetInt64());
        Assert.Equal("Cryolite", second.GetProperty("buy")[0].GetProperty("name").GetString());

        Assert.Equal(0, steps[4].GetProperty("trade").GetProperty("buy").GetArrayLength());
    }

    [Fact]
    public void Each_trade_loop_is_a_route_back_to_its_first_station()
    {
        var routes = Importer.Parse(Export("trade-loops"), "loops.json");

        Assert.Equal(3, routes.Count);
        Assert.All(routes, route =>
        {
            var steps = Steps(route.RouteData);
            Assert.Equal(ItineraryType.Trade, route.Type);
            Assert.Equal(4, steps.GetArrayLength());
            Assert.Equal(
                steps[0].GetProperty("trade").GetProperty("station").GetString(),
                steps[3].GetProperty("trade").GetProperty("station").GetString());
        });
    }

    [Fact]
    public void An_engineer_step_lists_its_blueprints_and_effects()
    {
        var steps = Steps(Assert.Single(Importer.Parse(Export("engineers"), "engineers.json")).RouteData);

        Assert.False(steps[0].TryGetProperty("engineer", out _));

        var engineer = steps[1].GetProperty("engineer");
        Assert.Equal("Lei Cheung", engineer.GetProperty("name").GetString());
        Assert.Equal("Kinetic Resistant Shields", engineer.GetProperty("works")[0].GetProperty("name").GetString());
        Assert.Equal(5, engineer.GetProperty("works")[0].GetProperty("grade").GetInt32());
        Assert.Equal("Lo-draw", engineer.GetProperty("works")[1].GetProperty("name").GetString());
        Assert.Equal(0, engineer.GetProperty("works")[1].GetProperty("grade").GetInt32());
    }

    [Theory]
    [InlineData("fleet-carrier", "ITINERARY_FLEET_CARRIER_NOT_SUPPORTED")]
    [InlineData("rocky-metal-empty", "ITINERARY_EMPTY_ROUTE")]
    public void An_export_without_a_usable_route_is_refused(string export, string code)
    {
        Assert.Equal(code, Assert.Throws<AppException>(() => Importer.Parse(Export(export), "x.json")).Code);
    }

    [Fact]
    public void A_tourist_route_becomes_a_road_to_riches_route()
    {
        using var converted = JsonDocument.Parse(
            Assert.Single(Importer.Parse(Encoding.UTF8.GetBytes(TouristRoute), "tourist.json")).RouteData);
        var root = converted.RootElement;

        Assert.Equal("Eafots WG-B c27-7", root.GetProperty("parameters").GetProperty("source").GetString());
        Assert.Equal("88", root.GetProperty("parameters").GetProperty("range").GetString());

        var systems = root.GetProperty("result");
        Assert.Equal(2, systems.GetArrayLength());

        // Le système de départ n'a pas de corps : une liste vide, jamais null.
        Assert.Equal(0, systems[0].GetProperty("bodies").GetArrayLength());

        var target = systems[1];
        Assert.Equal("Eafots JN-B d13-15", target.GetProperty("name").GetString());
        Assert.Equal(524648728435, target.GetProperty("id64").GetInt64());
        Assert.Equal(1, target.GetProperty("jumps").GetInt32());

        var body = target.GetProperty("bodies")[0];
        Assert.Equal(216173306762512243, body.GetProperty("id64").GetInt64());
        Assert.Equal("Eafots JN-B d13-15 A 4", body.GetProperty("name").GetString());
        Assert.Equal(1064.672371, body.GetProperty("distance_to_arrival").GetDouble());
        Assert.Equal(0, body.GetProperty("estimated_mapping_value").GetInt32());
    }

    [Theory]
    [InlineData("""{ "result": { "foo": 1 } }""")]
    [InlineData("[]")]
    [InlineData("pas du json")]
    public void Any_other_file_is_refused(string content)
    {
        var error = Assert.Throws<AppException>(() =>
            Importer.Parse(Encoding.UTF8.GetBytes(content), "other.json"));

        Assert.Equal("ITINERARY_INVALID_JSON_FORMAT", error.Code);
    }
}
