using System.Text;
using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Itineraries.Infrastructure;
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

    [Fact]
    public void A_road_to_riches_export_is_kept_as_is()
    {
        const string roadToRiches = """{ "parameters": { "source": "Sol" }, "result": [ { "name": "Sol", "id64": 10477373803, "jumps": 0, "bodies": [] } ] }""";

        Assert.Equal(roadToRiches, Importer.Parse(Encoding.UTF8.GetBytes(roadToRiches), "r2r.json"));
    }

    [Fact]
    public void A_tourist_route_becomes_a_road_to_riches_route()
    {
        using var converted = JsonDocument.Parse(Importer.Parse(Encoding.UTF8.GetBytes(TouristRoute), "tourist.json"));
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

    [Fact]
    public void Any_other_file_is_refused()
    {
        var error = Assert.Throws<AppException>(() =>
            Importer.Parse(Encoding.UTF8.GetBytes("""{ "result": { "foo": 1 } }"""), "other.json"));

        Assert.Equal("ITINERARY_INVALID_JSON_FORMAT", error.Code);
    }
}
