using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous.Galaxy;

public sealed class InhabitedSystemTests
{
    [Fact]
    public void La_demande_porte_la_position_et_exige_des_habitants()
    {
        var request = SpanshInhabitedSystemSource.ToRequest(new GalacticPosition(1, 2, 3));

        Assert.Equal("""{"x":1,"y":2,"z":3}""", request["reference_coords"]!.ToJsonString());
        Assert.Equal(1, (int)request["filters"]!["population"]!["value"]![0]!);
    }

    [Theory]
    [InlineData("""{"results":[{"name":"B352 Sector YU-X b1-1","distance":58.4}]}""", "B352 Sector YU-X b1-1")]
    [InlineData("""{"results":[]}""", null)]
    public void Le_plus_proche_est_lu(string json, string? expected)
    {
        using var document = JsonDocument.Parse(json);

        Assert.Equal(expected, SpanshInhabitedSystemSource.ToSystem(document.RootElement)?.Name);
    }
}
