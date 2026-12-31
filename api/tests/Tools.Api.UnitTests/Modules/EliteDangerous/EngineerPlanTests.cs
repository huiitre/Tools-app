using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class EngineerPlanTests
{
    private static readonly BlueprintIngredient Gold = new("gold", "Gold", "Or", "COMMODITY", null, 200);

    private static readonly List<Engineer> Engineers =
    [
        At("Near", 10, "Common knowledge."), At("Far", 100, "Common knowledge."), At("Middle", 60, "Common knowledge."),
        At("Tod 'The Blaster' McQuinn", 5, "Common knowledge."), At("Selene", 20, "From Tod McQuinn (grade 3-4)."),
        At("Didi", 30, "From Selene (grade 3-4)."), At("Lei", 40, "Common knowledge.") with { UnlockItems = [Gold] }
    ];

    private static Engineer At(string name, double x, string discovery) =>
        new(name, name, null, new GalacticPosition(x, 0, 0), discovery, null, null, null, false, false, []);

    private static EngineerStanding Open(string name, int rank) => new(0, name, "Unlocked", rank, 0);

    private static EngineerPlan Plan(List<EngineerStanding> standings, params ShoppingLine[] lines) => EngineerPlan.Of(
        new CommanderState("F1", "Test", new MaterialStock([new StockLine("iron", 5)], DateTime.UnixEpoch), null,
            new CargoStock([new StockLine("gold", 12)], DateTime.UnixEpoch), new EngineerStandings(standings, DateTime.UnixEpoch), []),
        new ShoppingList("F1", null, [], [.. lines], [], []), Engineers, GalacticPosition.Sol);

    private static ShoppingLine Line(long id, List<EngineerStanding> standings, params string[] engineers) => new(id, 3, [0, 0, 0, 0, 0], true,
        [.. engineers.Select(name => LineEngineer.Of(name, standings.FirstOrDefault(standing => standing.Name == name), 3))],
        [new StockLine("iron", 4)]);

    [Fact]
    public void Le_moins_d_arrets_puis_de_proche_en_proche_en_consommant_le_stock()
    {
        List<EngineerStanding> standings = [Open("Near", 5), Open("Middle", 5), Open("Far", 5)];
        var plan = Plan(standings, Line(1, standings, "Near", "Far"), Line(2, standings, "Far"), Line(3, standings, "Middle"));

        Assert.Equal([("Middle", 60, 0), ("Far", 40, 7)], plan.Visits.Select(visit => (visit.Engineer, visit.Distance, visit.Missing)));
        Assert.Equal([1, 2], plan.Visits[1].LineIds);
        Assert.Empty(plan.Unlocks);
    }

    [Fact]
    public void Ingenieur_au_rang_voulu_prefere_a_un_plus_proche_qui_ne_l_a_pas()
    {
        List<EngineerStanding> standings = [Open("Near", 1), Open("Far", 3)];
        Assert.Equal("Far", Plan(standings, Line(1, standings, "Near", "Far")).Visits.Single().Engineer);
    }

    [Fact]
    public void Deblocage_precede_de_ses_prerequis_et_au_plus_court()
    {
        List<EngineerStanding> standings = [Open("Tod 'The Blaster' McQuinn", 1)];
        var plan = Plan(standings, Line(1, standings, "Didi"), Line(2, standings, "Didi", "Lei"));

        Assert.Empty(plan.Visits);
        Assert.Equal(["Lei", "Tod 'The Blaster' McQuinn", "Selene", "Didi"], plan.Unlocks.Select(unlock => unlock.Engineer));
        Assert.Equal([2], plan.Unlocks[0].LineIds);
        Assert.Equal([1], plan.Unlocks[3].LineIds);
        Assert.Empty(plan.Unlocks[1].LineIds);
    }

    [Fact]
    public void Prerequis_au_rang_3_non_repris_et_objets_demandes_compares_au_stock()
    {
        List<EngineerStanding> standings = [Open("Tod 'The Blaster' McQuinn", 3)];
        var plan = Plan(standings, Line(1, standings, "Selene"));

        Assert.Equal(["Selene"], plan.Unlocks.Select(unlock => unlock.Engineer));
        Assert.Equal((200, 12), plan.Engineers.Single(card => card.Name == "Lei").UnlockItems.Select(item => (item.Needed, item.Owned)).Single());
        Assert.Equal("MEET", plan.Engineers.Single(card => card.Name == "Lei").Step);
    }
}
