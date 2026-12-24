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

    private static readonly CommanderEngineering State = new("F1", "Test",
        new MaterialStock([new StockLine("iron", 100), new StockLine("arsenic", 4)], DateTime.UnixEpoch), null, null,
        new EngineerStandings(
        [
            new EngineerStanding(1, "Farseer", "Unlocked", 5, 0),
            new EngineerStanding(2, "Martuuk", "Unlocked", 4, 0),
            new EngineerStanding(3, "Dekker", "Invited", null, null)
        ], DateTime.UnixEpoch), []);

    private static WishlistLine Line(long id, string? blueprint, List<int> rolls, string? experimental) =>
        new(id, "F1", 13, "FrameShiftDrive", null, "Frame Shift Drive", blueprint, rolls, experimental, DateTime.UnixEpoch);

    [Fact]
    public void Materiaux_cumules_sur_les_lignes_et_compares_au_stock()
    {
        var list = ShoppingList.Of(State,
            [Line(1, "Increased FSD Range", [2, 0, 0, 0, 3], "Mass Manager"), Line(2, "Increased FSD Range", [1, 0, 0, 0, 0], null)], null, Blueprints, []);

        Assert.Equal([("arsenic", 8, 4, 4), ("iron", 9, 100, 0)],
            list.Materials.Select(material => (material.Symbol, material.Needed, material.Owned, material.Missing)));
        Assert.Equal(DateTime.UnixEpoch, list.StockAt);
    }

    [Fact]
    public void Ingenieurs_prets_au_grade_voulu_d_abord()
    {
        var lines = ShoppingList.Of(State,
        [
            Line(1, "Increased FSD Range", [0, 0, 0, 0, 1], null),
            Line(2, "Increased FSD Range", [0, 0, 0, 0, 1], "Mass Manager"),
            Line(3, null, [0, 0, 0, 0, 0], "Mass Manager")
        ], null, Blueprints, []).Lines;

        Assert.Equal([("Farseer", true), ("Martuuk", false), ("Dekker", false)], lines[0].Engineers.Select(engineer => (engineer.Name, engineer.Ready)));
        Assert.Equal(["Farseer", "Martuuk"], lines[1].Engineers.Select(engineer => engineer.Name));
        Assert.All(lines[2].Engineers, engineer => Assert.True(engineer.Ready));
        Assert.Null(lines[2].TopGrade);
    }

    [Fact]
    public void Recette_disparue_signalee_et_stock_jamais_lu_compte_pour_zero()
    {
        var list = ShoppingList.Of(State with { Materials = null, Engineers = null },
            [Line(1, "Increased FSD Range", [1, 0, 0, 0, 0], "Inconnu"), Line(2, "Increased FSD Range", [1, 1, 0, 0, 0], null),
             Line(3, "Increased FSD Range", [1, 0, 0, 0, 0], null)], null, Blueprints, []);

        Assert.Equal([false, false, true], list.Lines.Select(line => line.Complete));
        Assert.Equal((3, 0, 3), (list.Materials[0].Needed, list.Materials[0].Owned, list.Materials[0].Missing));
        Assert.Null(list.StockAt);
        Assert.All(list.Lines[2].Engineers, engineer => Assert.Equal((null, false), (engineer.Progress, engineer.Ready)));
    }
}
