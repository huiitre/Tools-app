using System.Text;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.EdEngineer;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

// Entrées reprises des fichiers d'EDEngineer (commit 2cadd66), réduites aux champs utiles.
public sealed class EdEngineerReaderTests
{
    private const string Entries = """
        [
          { "Name": "Nickel", "FormattedName": "nickel", "Kind": "Material", "Subkind": "Raw", "Rarity": "VeryCommon", "OriginDetails": ["Surface prospecting"] },
          { "Name": "Biological Sample", "FormattedName": "biologicalsample", "Kind": "OdysseyIngredient", "Group": "Item", "OriginDetails": [] },
          { "Name": "Biological Sample", "FormattedName": "geneticsample", "Kind": "OdysseyIngredient", "Group": "Item", "OriginDetails": [] }
        ]
        """;

    private const string Blueprints = """
        [
          { "Type": "Plasma Accelerator", "Name": "Short Range Blaster", "Engineers": ["Etienne Dorn", "Zacariah Nemo"], "Grade": 1,
            "Ingredients": [{ "Name": "Nickel", "Size": 1 }],
            "Effects": [{ "Effect": "+27%", "Property": "Damage", "IsGood": true }] },
          { "Type": "Unlock", "Name": "Kit Fowler", "Engineers": ["Domino Green", "@Bartender"],
            "Ingredients": [{ "Name": "Biological Sample", "Size": 5 }, { "Name": "Inconnu", "Size": 1 }] }
        ]
        """;

    private static (List<EliteItem> Items, List<EliteRecipe> Recipes, List<string> Warnings) Read() =>
        EdEngineerReader.Read(WithBom(Entries), Encoding.UTF8.GetBytes(Blueprints));

    // Les vrais fichiers commencent par une marque d'ordre UTF-8.
    private static byte[] WithBom(string json) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(json)];

    [Fact]
    public void Recette_de_vaisseau_avec_ingenieurs_ingredient_par_symbole_et_effet()
    {
        var recipe = Read().Recipes[0];

        Assert.Equal(RecipeKind.ShipBlueprint, recipe.Kind);
        Assert.Equal(("Plasma Accelerator", "Short Range Blaster", 1), (recipe.Target, recipe.Name, recipe.Grade));
        Assert.Equal(["Etienne Dorn", "Zacariah Nemo"], recipe.Engineers);
        Assert.Equal(new RecipeIngredient("nickel", 1), Assert.Single(recipe.Ingredients));
        Assert.Equal(new RecipeEffect("Damage", "+27%", true), Assert.Single(recipe.Effects));
    }

    [Fact]
    public void Deblocage_vise_l_ingenieur_sans_marqueur_et_signale_l_ambiguite_et_l_inconnu()
    {
        var (_, recipes, warnings) = Read();
        var unlock = recipes[1];

        Assert.Equal((RecipeKind.EngineerUnlock, "Kit Fowler"), (unlock.Kind, unlock.Target));
        Assert.Equal(["Domino Green"], unlock.Engineers);
        Assert.Equal(new RecipeIngredient("biologicalsample", 5), Assert.Single(unlock.Ingredients));
        Assert.Equal(2, warnings.Count);
    }

    [Fact]
    public void Objets_avec_famille_grade_et_origine_sans_doublon_de_symbole()
    {
        var items = Read().Items;

        Assert.Equal(["nickel", "biologicalsample", "geneticsample"], items.Select(item => item.Symbol));
        Assert.Equal((ItemFamily.RawMaterial, 1), (items[0].Family, items[0].Grade));
        Assert.Equal(["Surface prospecting"], items[0].Origins);
    }
}
