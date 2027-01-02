using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class RollPlanTests
{
    private static readonly BlueprintIngredient Iron = new("iron", "Iron", "Fer", "RAW_MATERIAL", 1, 1);

    private static readonly BlueprintIndex Blueprints = new(
    [
        new Blueprint("Shield Booster", "Heavy Duty", false, [],
            [.. Enumerable.Range(1, 5).Select(grade => new BlueprintGrade(grade, [Iron], grade <= 3 ? ["Cheung", "Didi"] : ["Didi"], []))]),
        new Blueprint("Life Support", "Lightweight", false, [],
            [.. Enumerable.Range(1, 5).Select(grade => new BlueprintGrade(grade, [Iron], ["Turner"], []))]),
        new Blueprint("Armour", "Heavy Duty", false, [],
            [.. Enumerable.Range(1, 5).Select(grade => new BlueprintGrade(grade, [Iron], ["Didi"], []))]),
        new Blueprint("Shield Booster", "Super Capacitor", true, [], [new BlueprintGrade(null, [Iron], ["Didi"], [])])
    ]);

    private static EngineerStandings Ranks(int didi) => new(
    [
        new EngineerStanding(1, "Didi", "Unlocked", didi, 0),
        new EngineerStanding(2, "Cheung", "Unlocked", 5, 0),
        new EngineerStanding(3, "Turner", "Invited", null, null)
    ], DateTime.UnixEpoch);

    private static WishlistLine Booster(long id, params int[] rolls) =>
        new(id, "F1", null, "TinyHardpoint1", null, "Shield Booster", "Heavy Duty", [.. rolls], null, DateTime.UnixEpoch) { BuildId = 1 };

    private static WishlistLine Booster(long id) => Booster(id, 1, 2, 3, 4, 5);

    // Séries relevées dans les journaux du jeu : rang au début de l'amélioration, essais faits par grade.
    [Theory]
    [InlineData(1, new[] { 5, 5, 5, 5, 5 })]
    [InlineData(2, new[] { 4, 5, 5, 5, 5 })]
    [InlineData(3, new[] { 3, 4, 5, 5, 5 })]
    [InlineData(4, new[] { 2, 3, 4, 5, 5 })]
    [InlineData(5, new[] { 1, 2, 3, 4, 5 })]
    public void Essais_selon_le_rang(int rank, int[] expected) =>
        Assert.Equal(expected, RollPlan.Of([Booster(1)], Blueprints, Ranks(rank))[1].Rolls);

    [Theory]
    [InlineData(3, new[] { 4, 4, 5, 5, 5 })]
    [InlineData(4, new[] { 2, 4, 4, 5, 5 })]
    [InlineData(5, new[] { 1, 2, 4, 4, 5 })]
    public void Blindage_lourd_demande_un_essai_de_plus_quand_trois_s_arretent_a_99(int rank, int[] expected) =>
        Assert.Equal(expected, RollPlan.Of([Booster(1) with { Target = "Armour" }], Blueprints, Ranks(rank))[1].Rolls);

    [Fact]
    public void Le_premier_module_fait_monter_le_rang_pour_les_suivants()
    {
        var plan = RollPlan.Of([Booster(1), Booster(2), Booster(3, 1, 2, 3, 0, 0)], Blueprints, Ranks(1));

        Assert.Equal([5, 5, 5, 5, 5], plan[1].Rolls);
        Assert.Equal([1, 2, 3, 4, 5], plan[2].Rolls);
        Assert.Equal([1, 2, 3, 0, 0], plan[3].Rolls);
        Assert.Equal([null, 1L, null], plan.Values.Select(line => line.AfterLineId));
        Assert.All(RollPlan.Of([Booster(1), Booster(2)], Blueprints, Ranks(5)).Values, line => Assert.Null(line.AfterLineId));
    }

    [Fact]
    public void Un_module_arrete_au_grade_3_mene_au_rang_4_chez_un_ingenieur_pas_debloque()
    {
        WishlistLine LifeSupport(long id, params int[] rolls) => Booster(id, rolls) with { Target = "Life Support", Blueprint = "Lightweight" };
        var plan = RollPlan.Of([LifeSupport(1, 1, 2, 3, 0, 0), LifeSupport(2, 1, 2, 3, 4, 5)], Blueprints, Ranks(1));

        Assert.Equal([5, 5, 5, 0, 0], plan[1].Rolls);
        Assert.Equal([2, 3, 4, 5, 5], plan[2].Rolls);
        Assert.Equal([5, 5, 5, 0, 0], RollPlan.Of([LifeSupport(1, 1, 2, 3, 0, 0)], Blueprints, null)[1].Rolls);
    }

    [Fact]
    public void Une_ligne_a_la_main_garde_ses_essais_et_ne_fait_monter_le_rang_que_s_ils_suffisent()
    {
        var short_ = RollPlan.Of([Booster(1, 1, 1, 1, 1, 1) with { ManualRolls = true }, Booster(2)], Blueprints, Ranks(1));
        var enough = RollPlan.Of([Booster(1, 6, 6, 6, 6, 6) with { ManualRolls = true }, Booster(2)], Blueprints, Ranks(1));

        Assert.Equal([1, 1, 1, 1, 1], short_[1].Rolls);
        Assert.Equal([5, 5, 5, 5, 5], short_[2].Rolls);
        Assert.Equal([6, 6, 6, 6, 6], enough[1].Rolls);
        Assert.Equal([1, 2, 3, 4, 5], enough[2].Rolls);
    }

    [Fact]
    public void Experimental_seul_ou_plan_inconnu_ne_changent_aucun_rang()
    {
        var alone = Booster(1, 0, 0, 0, 0, 0) with { Blueprint = null, Experimental = "Super Capacitor" };
        var unknown = Booster(2) with { Blueprint = "Disparu" };
        var plan = RollPlan.Of([alone, unknown, Booster(3)], Blueprints, Ranks(1));

        Assert.Equal([0, 0, 0, 0, 0], plan[1].Rolls);
        Assert.Equal([1, 2, 3, 4, 5], plan[2].Rolls);
        Assert.Equal([5, 5, 5, 5, 5], plan[3].Rolls);
    }

    [Fact]
    public void Surplus_compte_une_fois_en_tout_mais_dans_chaque_projet_ouvert()
    {
        List<WishlistLine> wishlist = [Booster(1), Booster(2) with { BuildId = 2 }];
        var state = new CommanderState("F1", "Test", null, null, null, Ranks(1), []);
        var references = new ShoppingReferences(Blueprints, [], []);
        int Iron(long? buildId) => ShoppingLists.Of(state, wishlist, [], null, references, buildId).Materials[0].Needed;

        Assert.Equal(40, Iron(null));
        Assert.Equal(25, Iron(1));
        Assert.Equal(25, Iron(2));
        Assert.All(RollPlan.ByProject(wishlist, Blueprints, Ranks(1)), line => Assert.Equal([5, 5, 5, 5, 5], line.Rolls));
    }
}
