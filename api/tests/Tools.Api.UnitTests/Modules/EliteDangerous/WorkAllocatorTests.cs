using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class WorkAllocatorTests
{
    // « firmware » s'obtient contre des captures (6 contre 1) ou, en dernier recours, contre des archives (36 contre 1).
    private static readonly List<TraderMaterial> Materials =
    [
        new("capture", "capture", null, "ENCODED_MATERIAL", "Encryption Files", 5),
        new("archives", "archives", null, "ENCODED_MATERIAL", "Encryption Files", 4),
        new("firmware", "firmware", null, "ENCODED_MATERIAL", "Firmware", 5)
    ];

    private static WorkStep Step(int? grade, string symbol, int count) =>
        new(grade, [new BlueprintIngredient(symbol, symbol, null, "ENCODED_MATERIAL", null, count)]);

    private static Work Line(long id, params WorkStep[] steps) => new(0, id, true, null, [.. steps]);

    private static (List<Readiness> Results, List<MaterialTrade> Trades) Allocate(Dictionary<string, int> stock, params Work[] works) =>
        Allocate(Materials, stock, works);

    private static (List<Readiness> Results, List<MaterialTrade> Trades) Allocate(
        List<TraderMaterial> materials, Dictionary<string, int> stock, params Work[] works)
    {
        var needs = works.SelectMany(work => work.Steps).SelectMany(step => step.Needs)
            .GroupBy(need => need.Symbol).ToDictionary(group => group.Key, group => group.Sum(need => need.Count));
        var plan = new OrToolsTradePlanner().Plan(new TradeProblem(materials, stock, needs, works));
        var results = new WorkAllocator(stock, plan).Allocate(works);
        return ([.. works.Select(work => results[work])], plan.Trades);
    }

    [Fact]
    public void Un_materiau_ne_sert_qu_une_fois_et_un_module_incomplet_ne_prend_rien_aux_autres()
    {
        var (results, _) = Allocate(new() { ["iron"] = 5 },
            Line(1, Step(1, "iron", 9)), Line(2, Step(1, "iron", 3)), Line(3, Step(1, "iron", 3)));

        Assert.Equal(["LACKING", "READY", "LACKING"], results.Select(result => result.Status));
        Assert.Equal([7, 3], new[] { results[0], results[2] }.Select(result => result.Missing.Single().Count));
    }

    [Fact]
    public void Grade_faisable_et_reste_a_trouver_d_un_module_incomplet()
    {
        var (results, _) = Allocate(new() { ["iron"] = 5 }, Line(1, Step(1, "iron", 1), Step(2, "iron", 2), Step(3, "iron", 3)));

        Assert.Equal((2, 1), (results[0].ReachableGrade, results[0].Missing.Single().Count));
    }

    [Fact]
    public void Les_echanges_finissent_d_abord_des_modules()
    {
        // 12 captures donnent 2 firmwares : trop peu pour le premier module, assez pour le second.
        var (results, trades) = Allocate(new() { ["capture"] = 12 }, Line(1, Step(5, "firmware", 5)), Line(2, Step(5, "firmware", 2)));

        Assert.Equal([("LACKING", false), ("READY", true)], results.Select(result => (result.Status, result.NeedsTrades)));
        Assert.Equal(5, results[0].Missing.Single().Count);
        Assert.Equal([(12, 2)], trades.Select(trade => (trade.Give.Count, trade.Receive.Count)));
    }

    [Fact]
    public void Une_meme_paire_n_apparait_qu_une_fois_et_le_plus_cher_reste_en_dernier_recours()
    {
        var (results, trades) = Allocate(new() { ["capture"] = 12, ["archives"] = 36 },
            Line(1, Step(5, "firmware", 1)), Line(2, Step(5, "firmware", 1)), Line(3, Step(5, "firmware", 1)));

        Assert.All(results, result => Assert.Equal("READY", result.Status));
        Assert.Equal([("capture", 12, 2), ("archives", 36, 1)], trades.Select(trade => (trade.Give.Symbol, trade.Give.Count, trade.Receive.Count)));
    }

    [Theory]
    [InlineData("RAW_MATERIAL")]
    [InlineData("MANUFACTURED_MATERIAL")]
    [InlineData("ENCODED_MATERIAL")]
    public void Une_famille_que_les_echanges_couvrent_l_est_en_entier(string family)
    {
        // Le premier module prendrait 2 ruthéniums sur 12, or il les faut tous pour les 2 séléniums ; le tungstène suffit au phosphore.
        List<TraderMaterial> materials =
        [
            new("ruthenium", "ruthenium", null, family, "3", 4),
            new("tungsten", "tungsten", null, family, "5", 3),
            new("selenium", "selenium", null, family, "4", 4),
            new("phosphorus", "phosphorus", null, family, "2", 1)
        ];
        Dictionary<string, int> stock = new() { ["ruthenium"] = 12, ["tungsten"] = 6, ["iron"] = 1 };
        Work[] works = [Line(1, Step(1, "phosphorus", 9)), Line(2, Step(4, "selenium", 2)), Line(3, Step(1, "iron", 1))];

        var (results, trades) = Allocate(materials, stock, works);

        Assert.Equal([("READY", true), ("READY", true), ("READY", false)], results.Select(result => (result.Status, result.NeedsTrades)));
        Assert.Equal([("ruthenium", 12), ("tungsten", 6)], trades.Select(trade => (trade.Give.Symbol, trade.Give.Count)).Order());
    }

    [Fact]
    public void Un_module_attend_celui_qui_monte_l_ingenieur()
    {
        var waiting = Line(1, Step(1, "iron", 1)) with { AfterLineId = 2 };
        var raiser = Line(2, Step(1, "iron", 4));

        Assert.Equal(["AFTER_LINE", "LACKING"], Allocate(new() { ["iron"] = 3 }, waiting, raiser).Results.Select(result => result.Status));
        Assert.Equal(["READY", "READY"], Allocate(new() { ["iron"] = 5 }, waiting, raiser).Results.Select(result => result.Status));
        // Assez pour un seul : celui qui monte l'ingénieur.
        Assert.Equal(["LACKING", "READY"], Allocate(new() { ["iron"] = 4 }, waiting, raiser).Results.Select(result => result.Status));
    }

    [Fact]
    public void Premier_projet_servi_d_abord_et_ingenieur_bloque_jamais_pret()
    {
        var (results, _) = Allocate(new() { ["iron"] = 3 },
            Line(1, Step(1, "iron", 3)) with { Project = 1 }, Line(2, Step(1, "iron", 3)), Line(3, Step(1, "gold", 0)) with { Open = false });

        Assert.Equal(["LACKING", "READY", "LOCKED"], results.Select(result => result.Status));
    }

    [Fact]
    public void Manques_des_lignes_egaux_a_ceux_de_la_liste()
    {
        List<Blueprint> blueprints =
        [
            new("FSD", "Range", false, [], [new BlueprintGrade(5, [new BlueprintIngredient("firmware", "firmware", null, "ENCODED_MATERIAL", 5, 1)], ["Farseer"], [])])
        ];
        WishlistLine Wish(long id) => new(id, "F1", 1, "FrameShiftDrive", null, "FSD", "Range", [0, 0, 0, 0, 5], null, DateTime.UnixEpoch);
        var state = new CommanderState("F1", "Test", new MaterialStock([new StockLine("capture", 40)], DateTime.UnixEpoch), null, null,
            new EngineerStandings([new EngineerStanding(1, "Farseer", "Unlocked", 5, 0)], DateTime.UnixEpoch), []);

        var list = ShoppingLists.Of(state, [Wish(1), Wish(2)], [], null, new ShoppingReferences(new BlueprintIndex(blueprints), [], Materials));

        Assert.Equal(["READY", "LACKING"], list.Lines.Select(line => line.Readiness!.Status));
        Assert.Equal((4, 4), (list.Materials.Single().Uncovered, list.Lines[1].Readiness!.Missing.Single().Count));
    }
}
