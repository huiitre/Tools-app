using System.Text.Json;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Searches.Domain;
using Tools.Api.Modules.EliteDangerous.Searches.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class TravelPlanTests
{
    // Caspian relevé au journal le 26/12/2026.
    private static readonly MassStatistics Mass = new(0, 1175.7, 0, 128, 1.14, 0, 0);
    private static readonly JumpDrive Drive = new(7528.04, 6.8, 0.011, 2.5025, 6, 10.5);
    private static readonly TravelPlan Plan = new("Sol", "Colonia", true, false, 4, Mass, Drive);

    private static TravelProgress Progress(string json)
    {
        using var document = JsonDocument.Parse(json);
        return SpanshTravelRoutePlanner.ToProgress(document.RootElement);
    }

    private static string Finished(int supercharge) => $$"""
        { "state": "completed", "parameters": { "use_supercharge": {{supercharge}} }, "result": { "jumps": [
          { "name": "Sol", "id64": "1", "distance": 0, "has_neutron": false, "is_scoopable": true, "must_refuel": false },
          { "name": "Relais", "id64": "2", "distance": 80.5, "has_neutron": true, "is_scoopable": true, "must_refuel": true },
          { "name": "Colonia", "id64": "3", "distance": 400, "has_neutron": true, "is_scoopable": false, "must_refuel": true } ] } }
        """;

    [Fact]
    public void Sends_the_engineered_drive_with_a_point_as_decimal_separator()
    {
        var form = SpanshTravelRoutePlanner.ToForm(Plan).ToDictionary(field => field.Key, field => field.Value);

        Assert.Equal("7528.04", form["optimal_mass"]);
        Assert.Equal(1176.84, double.Parse(form["base_mass"], System.Globalization.CultureInfo.InvariantCulture), 6);
        Assert.Equal("6", form["supercharge_multiplier"]);
        Assert.Equal("10.5", form["range_boost"]);
        Assert.Equal(("1", "0", "4"), (form["use_supercharge"], form["refuel_every_scoopable"], form["cargo"]));
        Assert.DoesNotContain("range_boost", SpanshTravelRoutePlanner.ToForm(Plan with { Drive = Drive with { RangeBonus = 0 } }).Select(field => field.Key));
    }

    [Fact]
    public void Counts_the_stops_without_the_arrival()
    {
        var travel = Progress(Finished(1)).Travel!;

        Assert.Equal(("Sol", "Colonia", 2, 1, 1, 480.5), (travel.Source, travel.Destination, travel.Jumps, travel.Neutrons, travel.Refuels, travel.DistanceLy));
        using var route = JsonDocument.Parse(travel.RouteData);
        var step = route.RootElement.GetProperty("result")[1].GetProperty("travel");
        Assert.True(step.GetProperty("neutron").GetBoolean() && step.GetProperty("scoopable").GetBoolean() && step.GetProperty("refuel").GetBoolean());
    }

    [Fact]
    public void Without_neutrons_a_crossed_neutron_star_is_not_to_be_used()
    {
        var travel = Progress(Finished(0)).Travel!;

        Assert.Equal(0, travel.Neutrons);
        Assert.DoesNotContain("\"neutron\":true", travel.RouteData);
    }

    [Theory]
    [InlineData("""{ "state": "started", "status": "queued" }""", false)]
    [InlineData("""{ "error": "Unable to find route", "job": "BE76AB80" }""", true)]
    [InlineData("""{ "state": "completed", "status": "ok", "result": null }""", true)]
    [InlineData("""{ "state": "completed", "result": { "jumps": [ { "name": "Sol" } ] } }""", true)]
    public void Tells_a_running_plan_from_an_impossible_one(string json, bool finished)
    {
        Assert.Equal(new TravelProgress(finished, null), Progress(json));
    }

    [Theory]
    [InlineData("", "Colonia", 0)]
    [InlineData("Sol", " ", 0)]
    [InlineData("Sol", "sol ", 0)]
    [InlineData("Sol", "Colonia", -1)]
    public void Refuses_a_travel_that_makes_no_sense(string source, string destination, int cargo)
    {
        var ship = new ShipStatistics(0, Mass, new JumpStatistics(0, 0, 0, 0, 0, Drive), null!, null!, null!, null!, null!);

        Assert.Throws<AppException>(() => TravelPlan.For(new TravelRequest(source, destination, true, true, cargo), ship));
    }
}
