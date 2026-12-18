using Tools.Api.Modules.Bourse.Accounts.Domain;
using Tools.Api.Modules.Bourse.Analysis.Domain;
using Tools.Api.Modules.Bourse.Common.Domain;
using Tools.Api.Modules.Bourse.Imports.Domain;
using Tools.Api.Modules.Bourse.Instruments.Domain;
using Tools.Api.Modules.Bourse.Savings.Domain;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Bourse;

public sealed class BourseDomainTests
{
    private static DateOnly D(string date) => DateOnly.Parse(date);

    private static string CodeOf(Action action) => Assert.ThrowsAny<AppException>(action).Code;

    [Theory]
    [InlineData("IE0002XZSHO1")]
    [InlineData(" fr0011869353 ")]
    [InlineData("US0378331005")]
    public void Un_isin_valide_est_normalise(string isin)
    {
        Assert.Equal(isin.Trim().ToUpperInvariant(), Isin.Normalize(isin));
    }

    [Theory]
    [InlineData("IE0002XZSHO2")]
    [InlineData("IE0002XZSHO")]
    [InlineData("120002XZSHO1")]
    [InlineData("")]
    [InlineData(null)]
    public void Un_isin_invalide_est_refuse(string? isin)
    {
        Assert.Equal("BOURSE_ISIN_INVALID", CodeOf(() => Isin.Normalize(isin)));
    }

    [Fact]
    public void Un_compte_dans_le_futur_ou_d_un_type_inconnu_est_refuse()
    {
        var today = D("2026-12-18");
        Assert.Equal("BOURSE_ACCOUNT_OPENED_ON_FUTURE", CodeOf(() => Account.Create("fortuneo", "PEA", "PEA", D("2026-12-19"), today)));
        Assert.Equal("BOURSE_ACCOUNT_KIND_INVALID", CodeOf(() => Account.Create("fortuneo", "LIVRET", "PEA", D("2024-01-01"), today)));

        var account = Account.Create(" fortuneo ", "pea", " Mon PEA ", D("2024-01-01"), today);
        Assert.Equal(("FORTUNEO", AccountKind.Pea, "Mon PEA"), (account.Broker, account.Kind, account.Label));
    }

    [Fact]
    public void Deux_lignes_identiques_d_un_releve_ont_des_empreintes_distinctes_et_stables_d_un_releve_a_l_autre()
    {
        var line = new StatementLine("ETF", OperationType.Buy, D("2026-06-08"), new OperationAmounts(50m, 6.705m, 335.25m, 0m, 335.25m));
        var other = line with { Date = D("2026-06-09") };

        var first = StatementLines.CanonicalTexts(1, [line, line]);
        var overlapping = StatementLines.CanonicalTexts(1, [line, line, other]);

        Assert.NotEqual(first[0], first[1]);
        Assert.Equal(first, overlapping.Take(2));
        Assert.NotEqual(first[0], StatementLines.CanonicalTexts(2, [line])[0]);

        // 50.0 et 50 désignent la même quantité.
        var sameWithTrailingZero = line with { Amounts = line.Amounts with { Quantity = 50.0m } };
        Assert.Equal(first[0], StatementLines.CanonicalTexts(1, [sameWithTrailingZero])[0]);
    }

    [Fact]
    public void Le_tri_de_10_pourcent_sur_un_an_est_retrouve()
    {
        var rate = Xirr.Compute([new Cashflow(D("2025-01-01"), -1000m), new Cashflow(D("2026-01-01"), 1100m)]);

        Assert.NotNull(rate);
        Assert.Equal(0.10, rate!.Value, 6);
    }

    [Fact]
    public void Le_tri_n_existe_pas_sans_flux_de_signes_opposes()
    {
        Assert.Null(Xirr.Compute([new Cashflow(D("2025-01-01"), -1000m), new Cashflow(D("2026-01-01"), -10m)]));
    }

    [Fact]
    public void Un_livret_rapporte_a_partir_de_la_quinzaine_suivante_et_capitalise_au_31_decembre()
    {
        var product = new SavingsProduct("LIVRET_A", "Livret A", [new SavingsRate(D("2020-02-01"), 3m)]);
        var deposit = new[] { new Cashflow(D("2025-01-01"), 1000m) };

        // 23 quinzaines (du 16 janvier au 31 décembre) à 3 % / 24.
        Assert.Equal(1028.75m, SavingsSimulator.ValueAt(product, deposit, D("2026-01-01")));
        // Versé le 1er : rien avant le 16.
        Assert.Equal(1000m, SavingsSimulator.ValueAt(product, deposit, D("2025-01-15")));
        // Avant le versement, le livret est vide.
        Assert.Equal(0m, SavingsSimulator.ValueAt(product, deposit, D("2024-12-31")));
    }

    [Fact]
    public void Un_changement_de_taux_s_applique_a_partir_de_sa_date()
    {
        var product = new SavingsProduct("LDDS", "LDDS", [new SavingsRate(D("2020-02-01"), 2.4m), new SavingsRate(D("2025-08-01"), 1.2m)]);
        var deposit = new[] { new Cashflow(D("2024-12-31"), 2400m) };

        // Versé le 31/12 : rapporte dès le 1er janvier. Janvier → juillet : 14 quinzaines à 2,4 % (2,40 €) ;
        // août → décembre : 10 à 1,2 % (1,20 €).
        Assert.Equal(2400m + 14 * 2.4m + 10 * 1.2m, SavingsSimulator.ValueAt(product, deposit, D("2026-01-01")));
    }

    [Fact]
    public void La_fiscalite_du_pea_depend_des_5_ans()
    {
        var before = PeaTaxation.Estimate(D("2024-01-01"), 1100m, 100m, D("2026-12-18"));
        Assert.Equal((D("2029-01-01"), false, 31.40m, 1068.60m, 18.60m, 1081.40m),
            (before.FiveYearsOn, before.FiveYearsReached, before.TaxNow, before.NetIfSoldNow, before.TaxAfterFiveYears, before.NetIfSoldAfterFiveYears));

        var after = PeaTaxation.Estimate(D("2024-01-01"), 1100m, 100m, D("2029-01-01"));
        Assert.True(after.FiveYearsReached);
        Assert.Equal(18.60m, after.TaxNow);

        // Une perte n'est pas imposée.
        Assert.Equal(0m, PeaTaxation.Estimate(D("2024-01-01"), 900m, -100m, D("2026-12-18")).TaxNow);
    }

    [Fact]
    public void La_valorisation_d_un_achat_compte_le_courtage_et_compare_un_autre_instrument()
    {
        var buy = new Operation(1, 10, OperationType.Buy, D("2025-01-01"), new OperationAmounts(10m, 100m, 1000m, 10m, 1010m));
        var prices = new PriceHistory([new DailyPrice(D("2025-01-01"), 100m), new DailyPrice(D("2026-01-01"), 110m)]);
        var today = D("2026-01-01");

        var holding = PortfolioValuation.Holding(10, [buy], prices, today);
        Assert.Equal((10m, 1100m, 90m, 10m), (holding.Quantity, holding.Performance.Value, holding.Performance.Gain, holding.Performance.Fees));
        Assert.Equal(1100.0 / 1010 - 1, holding.Performance.AnnualizedReturn!.Value, 6);

        // 1 010 € au cours de 50 → 20,2 parts, qui valent 60 un an plus tard.
        var other = new PriceHistory([new DailyPrice(D("2024-12-31"), 50m), new DailyPrice(D("2026-01-01"), 60m)]);
        Assert.Equal(1212m, PortfolioValuation.Alternative([buy], other, today)!.Value);

        // Sans cours à la date de l'achat, la comparaison est impossible.
        var tooRecent = new PriceHistory([new DailyPrice(D("2025-06-01"), 50m)]);
        Assert.Null(PortfolioValuation.Alternative([buy], tooRecent, today));
    }

    [Fact]
    public void Un_rendement_annualise_n_est_pas_calcule_sous_un_mois()
    {
        var buy = new Operation(1, 10, OperationType.Buy, D("2026-12-10"), new OperationAmounts(10m, 100m, 1000m, 0m, 1000m));
        var prices = new PriceHistory([new DailyPrice(D("2026-12-18"), 105m)]);

        Assert.Null(PortfolioValuation.Lot(buy, prices, D("2026-12-18")).Performance.AnnualizedReturn);
    }

    [Fact]
    public void La_prevision_reprend_le_rendement_historique()
    {
        // Hausse régulière de 10 % par an, sans volatilité, sur 3 ans.
        var start = D("2023-01-01");
        var prices = Enumerable.Range(0, 3 * 365)
            .Select(day => new DailyPrice(start.AddDays(day), (decimal)(100 * Math.Pow(1.1, day / 365.25))))
            .ToList();

        var model = ProjectionModel.FromPrices(prices)!;
        var scenario = model.Project(1000m, 1);

        Assert.False(model.IsReliable);
        Assert.Equal(0.10, model.MedianAnnualReturn, 3);
        Assert.InRange(scenario.Median, 1099m, 1101m);
        Assert.InRange(scenario.Optimistic - scenario.Pessimistic, 0m, 1m);
    }

    [Fact]
    public void Une_prevision_exige_assez_de_cours()
    {
        Assert.Null(ProjectionModel.FromPrices([new DailyPrice(D("2026-01-01"), 10m)]));
    }
    private static List<DailyPrice> Prices(double annualGrowth, double dailySwing)
    {
        var start = D("2021-01-01");
        return Enumerable.Range(0, 5 * 365)
            .Select(day => new DailyPrice(start.AddDays(day),
                (decimal)(100 * Math.Pow(1 + annualGrowth, day / 365.25) * (day % 2 == 0 ? 1 + dailySwing : 1 - dailySwing))))
            .ToList();
    }

    [Fact]
    public void La_simulation_d_une_somme_seule_rejoint_la_formule_de_prevision()
    {
        var model = ProjectionModel.FromPrices(Prices(0.08, 0.01))!;
        var expected = model.Project(10_000m, 5);

        var point = PlanSimulator.Simulate([new PlanLine(model, 10_000m, 0m)], 60)[60];

        Assert.Equal(10_000m, point.Invested);
        Assert.InRange(point.Median / expected.Median, 0.97m, 1.03m);
        Assert.InRange(point.Pessimistic / expected.Pessimistic, 0.96m, 1.04m);
        Assert.InRange(point.Optimistic / expected.Optimistic, 0.96m, 1.04m);
    }

    [Fact]
    public void Les_versements_mensuels_capitalisent_chaque_mois()
    {
        // Sans volatilité, les trois scénarios valent la capitalisation exacte des versements.
        var model = ProjectionModel.FromPrices(Prices(0.10, 0))!;
        var point = PlanSimulator.Simulate([new PlanLine(model, 0m, 100m)], 12)[12];

        var expected = Enumerable.Range(1, 12).Sum(k => 100 * Math.Pow(Math.Exp(model.AnnualLogReturn), k / 12.0));
        Assert.Equal(1200m, point.Invested);
        Assert.InRange((double)point.Median, expected - 0.5, expected + 0.5);
        Assert.InRange(point.Optimistic - point.Pessimistic, 0m, 0.5m);
    }

    [Fact]
    public void Un_titre_sans_assez_de_cours_ne_varie_pas()
    {
        var points = PlanSimulator.Simulate([new PlanLine(null, 500m, 50m)], 24);

        Assert.Equal(25, points.Count);
        Assert.All(points, p => Assert.Equal(p.Invested, p.Median));
        Assert.Equal(1700m, points[24].Optimistic);
    }
}
