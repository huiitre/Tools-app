using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class MaterialTraderTests
{
    private static readonly TraderMaterial Codes = Encoded("codes", "Encryption Files", 2);
    private static readonly TraderMaterial Keys = Encoded("keys", "Encryption Files", 3);
    private static readonly TraderMaterial Archives = Encoded("archives", "Encryption Files", 4);
    private static readonly TraderMaterial Capture = Encoded("capture", "Encryption Files", 5);
    private static readonly TraderMaterial Solutions = Encoded("solutions", "Wake Scans", 3);
    private static readonly TraderMaterial Trajectories = Encoded("trajectories", "Wake Scans", 4);
    private static readonly TraderMaterial Exceptions = Encoded("exceptions", "Wake Scans", 5);
    private static readonly TraderMaterial Guardian = Encoded("guardian", "None", 4);
    private static readonly TraderMaterial Iron = new("iron", "Iron", null, "RAW_MATERIAL", "4", 1);

    private static readonly List<TraderMaterial> All =
        [Codes, Keys, Archives, Capture, Solutions, Trajectories, Exceptions, Guardian, Iron];

    private static TraderMaterial Encoded(string symbol, string category, int grade) =>
        new(symbol, symbol, null, "ENCODED_MATERIAL", category, grade);

    private static List<(string Give, int Given, string Receive, int Received)> Plan(
        Dictionary<string, int> stock, Dictionary<string, int> needs) =>
        [.. Trades(stock, needs).Select(trade => (trade.Give.Symbol, trade.Give.Count, trade.Receive.Symbol, trade.Receive.Count)).Order()];

    private static List<MaterialTrade> Trades(Dictionary<string, int> stock, Dictionary<string, int> needs) =>
        new OrToolsTradePlanner().Plan(Problem(stock, needs)).Trades;

    private static TradeProblem Problem(Dictionary<string, int> stock, Dictionary<string, int> needs)
    {
        var work = new Work(0, null, true, null,
            [new WorkStep(1, [.. needs.Select(need => new BlueprintIngredient(need.Key, need.Key, null, "ENCODED_MATERIAL", null, need.Value))])]);
        return new TradeProblem(All, stock, needs, [work]);
    }

    [Fact]
    public void Taux_du_courtier()
    {
        Assert.Equal((36, 1), Keys.RateTo(Capture));
        Assert.Equal((1, 9), Archives.RateTo(Codes));
        Assert.Equal((6, 1), Archives.RateTo(Trajectories));
        Assert.Equal((2, 1), Archives.RateTo(Solutions));
        Assert.Equal((2, 3), Capture.RateTo(Solutions));
        Assert.Equal((36, 1), Archives.RateTo(Exceptions));
        Assert.Null(Archives.RateTo(Iron));
        Assert.Null(Guardian.RateTo(Codes));
        Assert.Null(Archives.RateTo(Archives));
    }

    [Fact]
    public void Descend_dans_la_meme_categorie_plutot_que_de_monter()
    {
        Assert.Equal([("archives", 1, "keys", 3)], Plan(new() { ["archives"] = 75, ["solutions"] = 100 }, new() { ["keys"] = 3 }));
    }

    [Fact]
    public void A_valeur_egale_laisse_le_moins_d_unites_a_trouver()
    {
        // 2 trajectories couvrent 1 « solutions » ou 3 « codes », de même valeur : mieux vaut qu'il reste 1 unité que 3.
        Assert.Equal([("trajectories", 2, "codes", 3)], Plan(new() { ["trajectories"] = 2 }, new() { ["solutions"] = 1, ["codes"] = 3 }));
    }

    [Fact]
    public void Un_stock_plein_est_donne_d_abord()
    {
        // Vers « keys » : 2 trajectories ou 6 solutions perdent autant.
        Assert.Equal([("solutions", 6, "keys", 1)], Plan(new() { ["solutions"] = 200, ["trajectories"] = 50 }, new() { ["keys"] = 1 }));
        Assert.Equal([("trajectories", 2, "keys", 1)], Plan(new() { ["solutions"] = 50, ["trajectories"] = 150 }, new() { ["keys"] = 1 }));
    }

    [Fact]
    public void La_liste_deja_montree_est_gardee_a_resultat_egal()
    {
        // 2 trajectories ou 6 solutions se valent : sans liste montrée, le stock plein (solutions) serait donné.
        var problem = Problem(new() { ["solutions"] = 200, ["trajectories"] = 50 }, new() { ["keys"] = 1 });
        var shown = MaterialTrade.Of(Trajectories, 2, Keys, 1);

        Assert.Equal([shown], new OrToolsTradePlanner().Plan(problem with { Announced = [shown] }).Trades);
    }

    [Fact]
    public void La_liste_deja_montree_cede_a_une_meilleure()
    {
        // Une seule « keys » couverte par la liste montrée, deux possibles.
        var problem = Problem(new() { ["solutions"] = 6, ["trajectories"] = 2 }, new() { ["keys"] = 2 });

        Assert.Equal(2, new OrToolsTradePlanner().Plan(problem with { Announced = [MaterialTrade.Of(Trajectories, 2, Keys, 1)] }).Trades.Count);
    }

    [Fact]
    public void Un_echange_garde_la_liste_un_ramassage_la_refait()
    {
        var announced = new AnnouncedTrades([MaterialTrade.Of(Trajectories, 2, Keys, 1)], new Dictionary<string, int> { ["solutions"] = 12, ["iron"] = 5 });
        bool IsKept(Dictionary<string, int> stock) => announced.ToKeep(Problem(stock, [])).Count > 0;

        Assert.True(IsKept(new() { ["solutions"] = 12, ["iron"] = 5 }));
        Assert.True(IsKept(new() { ["solutions"] = 6, ["keys"] = 1, ["iron"] = 5 }));
        Assert.False(IsKept(new() { ["solutions"] = 15, ["iron"] = 5 }));
    }

    [Fact]
    public void Dit_la_categorie_de_chaque_materiau()
    {
        var trade = Assert.Single(Trades(new() { ["trajectories"] = 2 }, new() { ["keys"] = 1 }));

        Assert.Equal(("Wake Scans", "Encryption Files"), (trade.Give.Category, trade.Receive.Category));
    }

    [Fact]
    public void Donne_le_surplus_de_la_wishlist_jamais_ce_qu_elle_demande()
    {
        Assert.Equal([("archives", 2, "keys", 6)],
            Plan(new() { ["archives"] = 12 }, new() { ["archives"] = 10, ["keys"] = 9 }));
    }

    [Fact]
    public void Combine_plusieurs_sources_meme_la_montee_vers_une_autre_categorie()
    {
        Assert.Equal(
            [("archives", 36, "exceptions", 1), ("capture", 6, "exceptions", 1), ("trajectories", 6, "exceptions", 1)],
            Plan(new() { ["trajectories"] = 11, ["capture"] = 8, ["archives"] = 40 }, new() { ["exceptions"] = 3 }));
    }

    [Fact]
    public void Un_farm_de_n_importe_quoi_change_les_echanges()
    {
        Assert.Empty(Plan(new() { ["archives"] = 1 }, new() { ["trajectories"] = 1, ["solutions"] = 3 }));
        Assert.Equal([("capture", 2, "solutions", 3), ("capture", 2, "trajectories", 1)],
            Plan(new() { ["archives"] = 1, ["capture"] = 4 }, new() { ["trajectories"] = 1, ["solutions"] = 3 }));
    }

    [Fact]
    public void Ne_depasse_jamais_le_stock_maximum()
    {
        // 250 codes au plus : 249 en stock ne laissent la place à aucun échange de 3.
        Assert.Empty(Plan(new() { ["codes"] = 249, ["keys"] = 50 }, new() { ["codes"] = 252 }));
    }

    [Fact]
    public void Liste_filtree_sur_un_vaisseau_protege_les_besoins_des_autres()
    {
        List<Blueprint> blueprints =
        [
            new("FSD", "Keys", false, [], [new BlueprintGrade(1, [new BlueprintIngredient("keys", "keys", null, "ENCODED_MATERIAL", 3, 4)], [], [])]),
            new("FSD", "Archives", false, [], [new BlueprintGrade(1, [new BlueprintIngredient("archives", "archives", null, "ENCODED_MATERIAL", 4, 9)], [], [])])
        ];
        var state = new CommanderState("F1", "Test", new MaterialStock([new StockLine("archives", 10)], DateTime.UnixEpoch), null, null, null, []);
        WishlistLine Line(long id, int shipId, string blueprint) =>
            new(id, "F1", shipId, "FrameShiftDrive", null, "FSD", blueprint, [1, 0, 0, 0, 0], null, DateTime.UnixEpoch);

        var list = ShoppingLists.Of(state, [Line(1, 1, "Keys"), Line(2, 2, "Archives")], [], 1, new ShoppingReferences(new BlueprintIndex(blueprints), [], All));

        Assert.Equal([(4, 1)], list.Materials.Select(material => (material.Missing, material.Uncovered)));
        Assert.Equal(1, Assert.Single(list.Trades).Give.Count);
        Assert.Equal([1L], list.Lines.Select(line => line.LineId));
    }

    [Fact]
    public void Les_echanges_qui_vident_un_stock_plein_sont_en_tete()
    {
        List<Blueprint> blueprints =
            [new("FSD", "Keys", false, [], [new BlueprintGrade(1, [new BlueprintIngredient("codes", "codes", null, "ENCODED_MATERIAL", 2, 200),
                new BlueprintIngredient("exceptions", "exceptions", null, "ENCODED_MATERIAL", 5, 10)], [], [])])];
        var state = new CommanderState("F1", "Test",
            new MaterialStock([new StockLine("archives", 30), new StockLine("capture", 100)], DateTime.UnixEpoch), null, null, null, []);
        var line = new WishlistLine(1, "F1", 1, "FrameShiftDrive", null, "FSD", "Keys", [1, 0, 0, 0, 0], null, DateTime.UnixEpoch);

        var list = ShoppingLists.Of(state, [line], [], null, new ShoppingReferences(new BlueprintIndex(blueprints), [], All));

        Assert.Equal("capture", list.Trades[0].Give.Symbol);
        Assert.All(list.Materials, material => Assert.Equal(0, material.Uncovered));
    }
}
