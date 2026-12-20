using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Galaxy.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Conversion des astres de Spansh et d'EDSM au format du journal, sur des réponses réelles (décembre 2026).
public sealed class EdsmStyleBodyReaderTests
{
    private const string SpanshSystem = """
        {"name":"Eafots MH-K c22-7","bodies":[
          {"bodyId":34,"name":"Eafots MH-K c22-7 AB 4 b","type":"Planet","subType":"High metal content world",
           "distanceToArrival":1234.5,"isLandable":true,"gravity":0.5,"surfaceTemperature":180.2,"surfacePressure":0.01,
           "atmosphereType":"Thin Carbon dioxide-rich","atmosphereComposition":{"Carbon dioxide":96.7,"Sulphur dioxide":3.3},
           "volcanismType":"Major Rocky Magma","materials":{"Iron":21.1,"Nickel":16.0},"orbitalPeriod":2.0,
           "earthMasses":0.11,"terraformingState":"Not terraformable","parents":[{"Planet":31},{"Null":0}],
           "signals":{"genuses":["$Codex_Ent_Stratum_Genus_Name;"],"signals":{"$SAA_SignalType_Biological;":2,"$PlanetaryMiningLocation_Name;":15},"updateTime":"2026-12-02T03:51:43Z"},
           "updateTime":"2020-02-16T17:19:33Z"},
          {"bodyId":1,"name":"Eafots MH-K c22-7 A","type":"Star","subType":"K (Yellow-Orange) Star","luminosity":"Vab",
           "solarMasses":0.73,"distanceToArrival":0,"parents":[{"Null":0}]},
          {"bodyId":11,"name":"Eafots MH-K c22-7 A 6","type":"Planet","subType":"Water world","atmosphereType":"No atmosphere",
           "volcanismType":"No volcanism","terraformingState":"Terraformable","updateTime":"2026-12-20 14:49:17"},
          {"name":"Barycentre sans numéro","type":"Planet","subType":"Icy body"}
        ]}
        """;

    [Fact]
    public void Planete_ramenee_au_journal()
    {
        using var document = JsonDocument.Parse(SpanshSystem);
        var system = EdsmStyleBodyReader.ReadSystem(document.RootElement, 1998938279618, "spansh");

        Assert.Equal(3, system.Bodies.Count);
        var planet = system.Bodies.Single(b => b.BodyId == 34);
        Assert.Equal("High metal content body", planet.Type);
        Assert.Equal(0.5 * 9.80665, planet.Gravity!.Value, 6);
        Assert.Equal(0.01 * 101_325, planet.Pressure!.Value, 6);
        Assert.Equal("Thin Carbon dioxide-rich", planet.Atmosphere);
        Assert.Equal("CarbonDioxide", planet.AtmosphereComposition[0].Name);
        Assert.Equal("major rocky magma volcanism", planet.Volcanism);
        Assert.Equal("iron", planet.Materials[0].Name);
        Assert.Equal(2 * 86_400, planet.OrbitalPeriodS);
        Assert.Equal(2, planet.BiologicalSignals);
        Assert.Equal(["$Codex_Ent_Stratum_Genus_Name;"], planet.Genera);
        Assert.Equal("planet", planet.Parents[0].Kind);
        Assert.Equal(new DateTime(2026, 12, 2, 3, 51, 43, DateTimeKind.Utc), planet.UpdatedAt);
        Assert.False(planet.Terraformable);
    }

    [Fact]
    public void Etoile_et_monde_aquatique()
    {
        using var document = JsonDocument.Parse(SpanshSystem);
        var system = EdsmStyleBodyReader.ReadSystem(document.RootElement, 1, "spansh");

        var star = system.Bodies.Single(b => b.BodyId == 1);
        Assert.Equal("star", star.Kind);
        Assert.Equal("K", star.Type);
        Assert.Equal(0.73, star.StellarMass);

        var water = system.Bodies.Single(b => b.BodyId == 11);
        Assert.True(water.Terraformable);
        Assert.Null(water.Atmosphere);
        Assert.Null(water.Volcanism);
        Assert.Equal(new DateTime(2026, 12, 20, 14, 49, 17, DateTimeKind.Utc), water.UpdatedAt);
    }

    [Theory]
    [InlineData("Class III gas giant", "Sudarsky class III gas giant")]
    [InlineData("Rocky Ice world", "Rocky ice body")]
    [InlineData("Icy body", "Icy body")]
    public void Classes_de_planetes(string subType, string expected) =>
        Assert.Equal(expected, EdsmStyleBodyReader.JournalPlanetClass(subType));

    [Theory]
    [InlineData("White Dwarf (DA) Star", "DA")]
    [InlineData("Wolf-Rayet NC Star", "WNC")]
    [InlineData("M (Red giant) Star", "M_RedGiant")]
    [InlineData("T Tauri Star", "TTS")]
    public void Types_d_etoiles(string subType, string expected) =>
        Assert.Equal(expected, EdsmStyleBodyReader.JournalStarType(subType));

    [Theory]
    [InlineData("4.5.0.2", true)]
    [InlineData("4.2.1.0", true)]
    [InlineData("4.2.0.0", false)]
    [InlineData("4.0.0.1901", false)]
    [InlineData("", true)]
    public void Versions_qui_portent_le_foule(string version, bool expected) =>
        Assert.Equal(expected, EdGalaxyDataFootfallSource.CarriesFootfall(version));
}
