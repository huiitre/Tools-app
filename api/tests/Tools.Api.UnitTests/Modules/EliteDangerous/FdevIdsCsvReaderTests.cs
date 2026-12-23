using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.FdevIds;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Lignes reprises telles quelles des CSV d'EDCD/FDevIDs (décembre 2026).
public sealed class FdevIdsCsvReaderTests
{
    [Fact]
    public void Materiau_lu_avec_sa_famille_son_grade_et_son_symbole_en_minuscules()
    {
        var items = FdevIdsCsvReader.ReadMaterials("id,symbol,rarity,type,category,name\n128672318,Iron,1,Raw,4,Iron\n");

        Assert.Equal("iron", Assert.Single(items).Symbol);
        Assert.Equal((ItemFamily.RawMaterial, "Iron", "4", 1, 128672318L), (items[0].Family, items[0].Name, items[0].Category, items[0].Grade, items[0].FdevId));
    }

    [Fact]
    public void Module_garde_ses_champs_vides_a_null_et_deux_variantes_du_meme_symbole()
    {
        var modules = FdevIdsCsvReader.ReadModules(
            "id,symbol,category,name,mount,guidance,ship,class,rating,entitlement\n"
            + "128049441,Hpt_Cannon_Fixed_Huge,hardpoint,Cannon,Fixed,,,4,B,\n"
            + "129046187,Hpt_Cannon_Fixed_Huge,mercgear,Force Impact Cannon,Fixed,,,4,B,\n");

        Assert.Equal(2, modules.Count);
        Assert.Equal(
            new EliteModule(128049441, "hpt_cannon_fixed_huge", "hardpoint", "Cannon", "Fixed", null, null, 4, "B", null),
            modules[0]);
    }

    [Fact]
    public void Ligne_au_mauvais_nombre_de_colonnes_arrete_la_lecture()
    {
        Assert.Throws<FormatException>(() =>
            FdevIdsCsvReader.ReadCommodities("id,symbol,category,name\n128049152,Platinum,Metals,Platinum,en trop\n"));
    }

    [Fact]
    public void Lit_les_ingenieurs_avec_leur_identifiant_du_journal()
    {
        var engineer = Assert.Single(FdevIdsCsvReader.ReadEngineers(
            "id,system_address,market_id,name\n300160,3107241104074,128678023,Elvira Martuuk\n"));

        Assert.Equal(("Elvira Martuuk", 300160L, 3107241104074L, 128678023L),
            (engineer.Name, engineer.FdevId!.Value, engineer.SystemAddress!.Value, engineer.MarketId!.Value));
    }
}
