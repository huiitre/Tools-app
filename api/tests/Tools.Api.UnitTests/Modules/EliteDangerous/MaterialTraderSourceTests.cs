using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure.Spansh;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Courtier le plus proche : demande à Spansh et lecture de sa réponse.
public sealed class MaterialTraderSourceTests
{
    [Theory]
    [InlineData("RAW_MATERIAL", "Raw")]
    [InlineData("MANUFACTURED_MATERIAL", "Manufactured")]
    [InlineData("ENCODED_MATERIAL", "Encoded")]
    public void Chaque_famille_demande_son_type_de_courtier_autour_du_commandant(string family, string type)
    {
        var request = SpanshMaterialTraderSource.ToRequest(family, new GalacticPosition(1, 2, 3));

        Assert.Equal(type, request["filters"]!["material_trader"]!["value"]![0]!.GetValue<string>());
        Assert.Equal(2, request["reference_coords"]!["y"]!.GetValue<double>());
    }

    [Fact]
    public void Les_stations_gardent_l_ordre_de_Spansh_et_une_reponse_vide_ne_donne_rien()
    {
        using var found = JsonDocument.Parse("""
            {"results":[{"name":"Daqing Gateway","system_name":"Mimisina","distance":39.14,"distance_to_arrival":20.67},
             {"name":"Lem Dock","system_name":"Chaac","distance":41.5,"distance_to_arrival":663}]}
            """);
        using var empty = JsonDocument.Parse("""{"results":[]}""");

        Assert.Equal(
            [new NearestTrader("RAW_MATERIAL", "Daqing Gateway", "Mimisina", 39.14, 20.67), new NearestTrader("RAW_MATERIAL", "Lem Dock", "Chaac", 41.5, 663)],
            SpanshMaterialTraderSource.ToTraders("RAW_MATERIAL", found.RootElement));
        Assert.Empty(SpanshMaterialTraderSource.ToTraders("RAW_MATERIAL", empty.RootElement));
    }
}
