using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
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
        [.. new MaterialTrader(All, stock, needs)
            .Plan(needs.ToDictionary(need => need.Key, need => Math.Max(0, need.Value - stock.GetValueOrDefault(need.Key))))
            .Select(trade => (trade.Give.Symbol, trade.Give.Count, trade.Receive.Symbol, trade.Receive.Count))];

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
    public void Descend_dans_la_meme_categorie_avant_tout_sans_prendre_un_grade_inutile()
    {
        Assert.Equal([("archives", 1, "keys", 3)],
            Plan(new() { ["codes"] = 250, ["archives"] = 5, ["capture"] = 100, ["solutions"] = 200 }, new() { ["keys"] = 3 }));
    }

    [Fact]
    public void Dit_la_categorie_de_chaque_materiau()
    {
        var trade = Assert.Single(new MaterialTrader(All, new Dictionary<string, int> { ["trajectories"] = 2 }, new Dictionary<string, int>())
            .Plan(new Dictionary<string, int> { ["keys"] = 1 }));

        Assert.Equal(("Wake Scans", "Encryption Files"), (trade.Give.Category, trade.Receive.Category));
    }

    [Fact]
    public void A_perte_egale_le_plus_rare_d_abord()
    {
        // Vers « keys » : 2 trajectories ou 6 solutions perdent autant.
        Assert.Equal([("trajectories", 2, "keys", 1)],
            Plan(new() { ["solutions"] = 200, ["trajectories"] = 50 }, new() { ["keys"] = 1 }));
    }

    [Fact]
    public void Donne_le_surplus_de_la_wishlist_jamais_ce_qu_elle_demande()
    {
        Assert.Equal([("archives", 2, "keys", 6)],
            Plan(new() { ["archives"] = 12 }, new() { ["archives"] = 10, ["keys"] = 9 }));
    }

    [Fact]
    public void Combine_plusieurs_sources_et_garde_la_montee_vers_une_autre_categorie_pour_la_fin()
    {
        Assert.Equal(
            [("trajectories", 6, "exceptions", 1), ("capture", 6, "exceptions", 1), ("archives", 36, "exceptions", 1)],
            Plan(new() { ["trajectories"] = 11, ["capture"] = 8, ["archives"] = 40 }, new() { ["exceptions"] = 3 }));
    }

    [Fact]
    public void Un_farm_de_n_importe_quoi_change_les_echanges()
    {
        Assert.Empty(Plan(new() { ["archives"] = 1 }, new() { ["trajectories"] = 1, ["solutions"] = 3 }));
        Assert.Equal([("capture", 2, "trajectories", 1), ("capture", 2, "solutions", 3)],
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

        var list = ShoppingList.Of(state, [Line(1, 1, "Keys"), Line(2, 2, "Archives")], [], 1, new ShoppingReferences(new BlueprintIndex(blueprints), [], All));

        Assert.Equal([(4, 1)], list.Materials.Select(material => (material.Missing, material.Uncovered)));
        Assert.Equal(1, Assert.Single(list.Trades).Give.Count);
        Assert.Equal([1L], list.Lines.Select(line => line.LineId));
    }
}
