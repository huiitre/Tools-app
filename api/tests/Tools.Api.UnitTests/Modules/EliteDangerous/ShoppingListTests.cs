using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class ShoppingListTests
{
    private static readonly BlueprintIngredient Iron = new("iron", "Iron", "Fer", "RAW_MATERIAL", 1, 1);
    private static readonly BlueprintIngredient Arsenic = new("arsenic", "Arsenic", null, "RAW_MATERIAL", 2, 1);

    private static readonly List<Blueprint> Blueprints =
    [
        new("Frame Shift Drive", "Increased FSD Range", false, [],
        [
            new BlueprintGrade(1, [Iron], ["Farseer", "Martuuk", "Dekker"], []),
            new BlueprintGrade(5, [Iron with { Count = 2 }, Arsenic], ["Farseer", "Martuuk", "Dekker"], [])
        ]),
        new("Frame Shift Drive", "Mass Manager", true, [],
            [new BlueprintGrade(null, [Arsenic with { Count = 5 }], ["Farseer", "Martuuk"], [])])
    ];

    private static readonly ShoppingReferences References = new(new BlueprintIndex(Blueprints), [], []);

    private static readonly CommanderState State = new("F1", "Test",
        new MaterialStock([new StockLine("iron", 100), new StockLine("arsenic", 4)], DateTime.UnixEpoch), null, null,
        new EngineerStandings(
        [
            new EngineerStanding(1, "Farseer", "Unlocked", 5, 0),
            new EngineerStanding(2, "Martuuk", "Unlocked", 4, 0),
            new EngineerStanding(3, "Dekker", "Invited", null, null)
        ], DateTime.UnixEpoch), []);

    private static WishlistLine Line(long id, string? blueprint, List<int> rolls, string? experimental) =>
        new(id, "F1", 13, "FrameShiftDrive", null, "Frame Shift Drive", blueprint, rolls, experimental, DateTime.UnixEpoch) { ManualRolls = true };

    [Fact]
    public void Materiaux_cumules_sur_les_lignes_et_compares_au_stock()
    {
        var list = ShoppingLists.Of(State,
            [Line(1, "Increased FSD Range", [2, 0, 0, 0, 3], "Mass Manager"), Line(2, "Increased FSD Range", [1, 0, 0, 0, 0], null)], [], null, References);

        Assert.Equal([("arsenic", 8, 4, 4), ("iron", 9, 100, 0)],
            list.Materials.Select(material => (material.Symbol, material.Needed, material.Owned, material.Missing)));
        Assert.Equal(DateTime.UnixEpoch, list.StockAt);
    }

    [Fact]
    public void Ingenieurs_prets_au_grade_voulu_d_abord()
    {
        var lines = ShoppingLists.Of(State,
        [
            Line(1, "Increased FSD Range", [0, 0, 0, 0, 1], null),
            Line(2, "Increased FSD Range", [0, 0, 0, 0, 1], "Mass Manager"),
            Line(3, null, [0, 0, 0, 0, 0], "Mass Manager")
        ], [], null, References).Lines;

        Assert.Equal([("Farseer", true), ("Martuuk", false), ("Dekker", false)], lines[0].Engineers.Select(engineer => (engineer.Name, engineer.Ready)));
        Assert.Equal(["Farseer", "Martuuk"], lines[1].Engineers.Select(engineer => engineer.Name));
        Assert.All(lines[2].Engineers, engineer => Assert.True(engineer.Ready));
        Assert.Null(lines[2].TopGrade);
    }

    [Fact]
    public void Recette_disparue_signalee_et_stock_jamais_lu_compte_pour_zero()
    {
        var list = ShoppingLists.Of(State with { Materials = null, Engineers = null },
            [Line(1, "Increased FSD Range", [1, 0, 0, 0, 0], "Inconnu"), Line(2, "Increased FSD Range", [1, 1, 0, 0, 0], null),
             Line(3, "Increased FSD Range", [1, 0, 0, 0, 0], null)], [], null, References);

        Assert.Equal([false, false, true], list.Lines.Select(line => line.Complete));
        Assert.Equal((3, 0, 3), (list.Materials[0].Needed, list.Materials[0].Owned, list.Materials[0].Missing));
        Assert.Null(list.StockAt);
        Assert.All(list.Lines[2].Engineers, engineer => Assert.Equal((null, false), (engineer.Progress, engineer.Ready)));
    }

    [Fact]
    public void Recettes_hors_vaisseau_comptees_avec_le_casier_et_la_soute_mais_pas_sous_un_filtre()
    {
        var graphene = new BlueprintIngredient("graphene", "Graphene", null, "MICRO_RESOURCE", null, 5);
        var tea = new BlueprintIngredient("fujintea", "Fujin Tea", null, "RARE_COMMODITY", null, 2);
        var references = References with { Crafts = [new CraftRecipe("ON_FOOT_MODIFICATION", "Suit", "Mod", null, [graphene, tea], ["Farseer", "Dekker"], [])] };
        var state = State with
        {
            ShipLocker = new ShipLockerStock([], [new StockLine("graphene", 7)], [], [], DateTime.UnixEpoch),
            Cargo = new CargoStock([new StockLine("fujintea", 1)], DateTime.UnixEpoch)
        };
        List<CraftWish> wishes = [new("F1", "ON_FOOT_MODIFICATION", "Suit", "Mod", null, 2), new("F1", "SYNTHESIS", "X", "Disparue", 1, 1)];

        var list = ShoppingLists.Of(state, [], wishes, null, references);

        Assert.Equal([("fujintea", 4, 1, 3), ("graphene", 10, 7, 3)],
            list.Materials.Select(material => (material.Symbol, material.Needed, material.Owned, material.Missing)));
        Assert.Equal([true, false], list.Crafts.Select(craft => craft.Complete));
        Assert.Equal([("Farseer", true), ("Dekker", false)], list.Crafts[0].Engineers.Select(engineer => (engineer.Name, engineer.Ready)));

        var filtered = ShoppingLists.Of(state, [], wishes, 13, references);
        Assert.Empty(filtered.Materials);
        Assert.Empty(filtered.Crafts);
    }

    [Theory]
    [InlineData("Mod", 0, true)]
    [InlineData("Disparue", 0, true)]
    [InlineData("Mod", 3, true)]
    [InlineData("Disparue", 1, false)]
    [InlineData("Mod", -1, false)]
    [InlineData("Mod", 1000, false)]
    public void Quantite_voulue_verifiee(string name, int quantity, bool valid)
    {
        List<CraftRecipe> recipes = [new("SYNTHESIS", "X", "Mod", 1, [], [], [])];
        Assert.Equal(valid, new CraftWish("F1", "SYNTHESIS", "X", name, 1, quantity).Problem(recipes) is null);
    }
}
