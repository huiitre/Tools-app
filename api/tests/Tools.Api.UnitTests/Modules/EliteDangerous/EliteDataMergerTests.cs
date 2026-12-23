using Tools.Api.Modules.EliteDangerous.Extraction.Application;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class EliteDataMergerTests
{
    private static EliteItem Item(string symbol, ItemFamily family, int? grade = null, long? fdevId = null, params string[] origins) =>
        new(symbol, family, symbol, null, grade, fdevId, origins);

    private static EliteRecipe Recipe(string name, params RecipeIngredient[] ingredients) =>
        new(RecipeKind.ShipBlueprint, "Frame Shift Drive", name, 5, ["Felicity Farseer"], ingredients, []);

    private static EliteSourceData Data(EliteItem[]? items = null, EliteRecipe[]? recipes = null) =>
        new(items ?? [], [], recipes ?? [], [], []);

    [Fact]
    public void Premiere_source_gagne_et_les_suivantes_remplissent_les_champs_vides()
    {
        var (catalogue, warnings) = EliteDataMerger.Merge(
        [
            ("fdevids", Data([Item("iron", ItemFamily.RawMaterial, 1, 128672318)])),
            ("edengineer", Data([Item("iron", ItemFamily.RawMaterial, 1, null, "Surface prospecting")]))
        ]);

        var iron = Assert.Single(catalogue.Items);
        Assert.Equal((128672318L, 1), (iron.FdevId, iron.Grade));
        Assert.Equal(["Surface prospecting"], iron.Origins);
        Assert.Empty(warnings);
    }

    [Fact]
    public void Desaccord_et_donnee_fixe_redondante_sont_signales()
    {
        var (catalogue, warnings) = EliteDataMerger.Merge(
        [
            ("eddiscovery-fixed", Data([Item("tg_abrasion02", ItemFamily.ManufacturedMaterial, 3)])),
            ("fdevids", Data([Item("tg_abrasion02", ItemFamily.ManufacturedMaterial, 4)]))
        ]);

        Assert.Equal(3, Assert.Single(catalogue.Items).Grade);
        Assert.Equal(2, warnings.Count);
        Assert.Contains(warnings, warning => warning.StartsWith("Donnée fixe devenue redondante"));
        Assert.Contains(warnings, warning => warning.StartsWith("Désaccord sur tg_abrasion02"));
    }

    [Fact]
    public void Recette_entiere_de_la_premiere_source_et_ingredient_inconnu_signale()
    {
        var (catalogue, warnings) = EliteDataMerger.Merge(
        [
            ("eddiscovery-fixed", Data(recipes: [Recipe("Increased Range", new RecipeIngredient("iron", 1))])),
            ("edengineer", Data([Item("iron", ItemFamily.RawMaterial)], [Recipe("Increased Range", new RecipeIngredient("inconnu", 2))]))
        ]);

        Assert.Equal(new RecipeIngredient("iron", 1), Assert.Single(Assert.Single(catalogue.Recipes).Ingredients));
        Assert.Empty(warnings);
    }
}
