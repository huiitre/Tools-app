namespace Tools.Api.Modules.Bourse.Analysis.Domain;

// Un titre du plan : somme de départ et versement mensuel. Sans modèle (trop peu de cours), il ne varie pas.
public sealed record PlanLine(ProjectionModel? Model, decimal Initial, decimal Monthly);

public sealed record PlanPoint(int Month, decimal Invested, decimal Pessimistic, decimal Median, decimal Optimistic);

// Simulation mois par mois d'un portefeuille alimenté chaque mois : des milliers de trajectoires tirées
// du rendement et de la volatilité passés de chaque titre, puis lecture des déciles 10, 50 et 90.
// Tous les titres subissent le même choc de marché chaque mois (corrélation totale) : deux ETF actions
// bougent presque ensemble, les supposer indépendants donnerait une fourchette trop rassurante.
// shortcut: courtage des achats mensuels ignoré, à ajouter si l'écart devient visible.
public static class PlanSimulator
{
    public const int Paths = 5000;
    private const int Seed = 20261218;

    public static List<PlanPoint> Simulate(IReadOnlyList<PlanLine> lines, int months)
    {
        var steps = lines
            .Select(l => l.Model is null
                ? (Drift: 0.0, Shock: 0.0)
                : (Drift: l.Model.AnnualLogReturn / 12, Shock: l.Model.AnnualVolatility * Math.Sqrt(1.0 / 12)))
            .ToArray();
        var initial = lines.Select(l => (double)l.Initial).ToArray();
        var monthly = lines.Select(l => (double)l.Monthly).ToArray();

        // totals[m][p] : valeur du portefeuille de la trajectoire p à la fin du mois m.
        var totals = new double[months + 1][];
        for (var m = 0; m <= months; m++) totals[m] = new double[Paths];

        // Graine fixe : la même demande donne toujours le même résultat.
        var random = new Random(Seed);
        var values = new double[lines.Count];

        for (var p = 0; p < Paths; p++)
        {
            Array.Copy(initial, values, values.Length);
            totals[0][p] = values.Sum();

            for (var m = 1; m <= months; m++)
            {
                var z = NextGaussian(random);
                var total = 0.0;
                for (var i = 0; i < values.Length; i++)
                {
                    values[i] = (values[i] + monthly[i]) * Math.Exp(steps[i].Drift + steps[i].Shock * z);
                    total += values[i];
                }
                totals[m][p] = total;
            }
        }

        var initialSum = lines.Sum(l => l.Initial);
        var monthlySum = lines.Sum(l => l.Monthly);

        return Enumerable.Range(0, months + 1)
            .Select(m =>
            {
                Array.Sort(totals[m]);
                return new PlanPoint(m, initialSum + monthlySum * m,
                    Round(Percentile(totals[m], 0.10)), Round(Percentile(totals[m], 0.50)), Round(Percentile(totals[m], 0.90)));
            })
            .ToList();
    }

    // Box-Muller : un tirage de loi normale centrée réduite.
    private static double NextGaussian(Random random)
    {
        var u1 = 1.0 - random.NextDouble();
        var u2 = random.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    private static double Percentile(double[] sorted, double rank) => sorted[(int)Math.Round(rank * (sorted.Length - 1))];

    private static decimal Round(double value) => Math.Round((decimal)value, 2);
}
