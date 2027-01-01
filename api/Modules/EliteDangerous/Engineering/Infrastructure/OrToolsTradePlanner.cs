using Google.OrTools.LinearSolver;
using Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Infrastructure;

// Optimisation en nombres entiers (OR-Tools, moteur SCIP) : chaque but est atteint sans rien perdre sur les précédents.
public sealed class OrToolsTradePlanner : ITradePlanner
{
    // Passé ce délai, la meilleure solution trouvée est gardée. Le dernier but ne change que le choix des matériaux donnés.
    private const int MainGoalMilliseconds = 1500;
    private const int LastGoalMilliseconds = 400;

    public TradePlan Plan(TradeProblem problem)
    {
        var possible = problem.PossibleTrades();
        if (possible.Count == 0 && problem.Works.Count == 0)
        {
            return new TradePlan([], []);
        }

        using var solver = Solver.CreateSolver("SCIP") ?? throw new InvalidOperationException("Moteur SCIP d'OR-Tools indisponible.");
        var times = possible.Select(trade => solver.MakeIntVar(0, trade.MaxTimes, "")).ToList();
        var ready = problem.Works.Select(work => solver.MakeIntVar(0, work.Open ? 1 : 0, "")).ToList();
        LimitToSurplusAndRoom(solver, problem, possible, times);
        var shortages = AddShortages(solver, problem, possible, times);
        ReadyWorksShareTheStock(solver, problem, possible, times, ready);
        ReadyAfterTheirRaiser(solver, problem.Works, ready);

        var worth = problem.Materials.ToDictionary(material => material.Symbol, material => material.Worth);
        // Un travail prêt de plus pèse toujours davantage que l'ordre des projets, qui ne fait que départager.
        var lastProject = problem.Works.Select(work => work.Project).DefaultIfEmpty().Max();
        var onePerWork = problem.Works.Count * lastProject + 1;
        List<Term> mostReady = [.. ready.Select((work, index) => new Term(work, -(onePerWork + lastProject - problem.Works[index].Project)))];
        List<Term> leastFarm = [.. shortages.Select(shortage => new Term(shortage.Value, worth.GetValueOrDefault(shortage.Key, 1)))];
        // À valeur égale (1 grade 2 pour 3 grade 1), sans ce but le manque d'une famille changerait au hasard d'un calcul à l'autre.
        List<Term> fewestUnits = [.. shortages.Values.Select(shortage => new Term(shortage, 1))];
        List<Term> fullestFirst =
        [
            .. possible.Select((trade, index) => new Term(times[index], trade.GiveCount * trade.Give.Worth * (1.01 - problem.Fill(trade.Give))))
        ];

        Reach(solver, mostReady, MainGoalMilliseconds);
        Reach(solver, leastFarm, MainGoalMilliseconds);
        Reach(solver, fewestUnits, MainGoalMilliseconds);
        Reach(solver, FewestNewTrades(solver, problem, possible, times), MainGoalMilliseconds);
        Minimize(solver, fullestFirst, LastGoalMilliseconds);

        return new TradePlan(
            [.. possible.Select((trade, index) => (Trade: trade, Times: Value(times[index]))).Where(chosen => chosen.Times > 0).Select(chosen => chosen.Trade.Times(chosen.Times))],
            [.. problem.Works.Where((_, index) => Value(ready[index]) == 1)]);
    }

    private static void LimitToSurplusAndRoom(Solver solver, TradeProblem problem, List<PossibleTrade> possible, List<Variable> times)
    {
        foreach (var given in possible.Select((trade, index) => (trade, index)).GroupBy(item => item.trade.Give.Symbol))
        {
            var limit = solver.MakeConstraint(0, problem.Surplus(given.Key));
            foreach (var (trade, index) in given)
            {
                limit.SetCoefficient(times[index], trade.GiveCount);
            }
        }
        foreach (var received in possible.Select((trade, index) => (trade, index)).GroupBy(item => item.trade.Receive))
        {
            var limit = solver.MakeConstraint(0, problem.Room(received.Key));
            foreach (var (trade, index) in received)
            {
                limit.SetCoefficient(times[index], trade.ReceiveCount);
            }
        }
    }

    // Une variable par matériau manquant : ce qui reste à farmer une fois les échanges faits.
    private static Dictionary<string, Variable> AddShortages(Solver solver, TradeProblem problem, List<PossibleTrade> possible, List<Variable> times)
    {
        var shortages = new Dictionary<string, Variable>();
        foreach (var (symbol, missing) in problem.Missing())
        {
            var shortage = solver.MakeIntVar(0, missing, "");
            var covered = solver.MakeConstraint(missing, double.PositiveInfinity);
            covered.SetCoefficient(shortage, 1);
            AddReceived(covered, symbol, 1, possible, times);
            shortages[symbol] = shortage;
        }
        return shortages;
    }

    // Une variable par échange : ce qui dépasse la liste déjà montrée.
    private static List<Term> FewestNewTrades(Solver solver, TradeProblem problem, List<PossibleTrade> possible, List<Variable> times)
    {
        if (problem.Announced.Count == 0)
        {
            return [];
        }
        var announced = problem.Announced.ToDictionary(trade => (trade.Give.Symbol, trade.Receive.Symbol), trade => trade.Give.Count);
        var goal = new List<Term>();
        for (var index = 0; index < possible.Count; index++)
        {
            var trade = possible[index];
            var known = announced.GetValueOrDefault((trade.Give.Symbol, trade.Receive.Symbol)) / trade.GiveCount;
            var added = solver.MakeIntVar(0, trade.MaxTimes, "");
            var beyond = solver.MakeConstraint(-known, double.PositiveInfinity);
            beyond.SetCoefficient(added, 1);
            beyond.SetCoefficient(times[index], -1);
            goal.Add(new Term(added, 1));
        }
        return goal;
    }

    private static void ReadyWorksShareTheStock(
        Solver solver, TradeProblem problem, List<PossibleTrade> possible, List<Variable> times, List<Variable> ready)
    {
        var uses = problem.Works
            .SelectMany((work, index) => work.Steps.SelectMany(step => step.Needs).Select(need => (need.Symbol, need.Count, index)))
            .GroupBy(use => use.Symbol);
        foreach (var use in uses)
        {
            var stock = solver.MakeConstraint(double.NegativeInfinity, problem.Owned(use.Key));
            foreach (var work in use.GroupBy(item => item.index))
            {
                stock.SetCoefficient(ready[work.Key], work.Sum(item => item.Count));
            }
            AddReceived(stock, use.Key, -1, possible, times);
        }
    }

    // Un module qui attend un ingénieur n'est prêt que si celui qui le monte l'est.
    private static void ReadyAfterTheirRaiser(Solver solver, IReadOnlyList<Work> works, List<Variable> ready)
    {
        for (var index = 0; index < works.Count; index++)
        {
            if (works[index].AfterLineId is not { } raiserId)
            {
                continue;
            }
            var wait = solver.MakeConstraint(double.NegativeInfinity, 0);
            wait.SetCoefficient(ready[index], 1);
            var raiser = works.ToList().FindIndex(work => work.LineId == raiserId);
            if (raiser >= 0)
            {
                wait.SetCoefficient(ready[raiser], -1);
            }
        }
    }

    private static void AddReceived(Constraint constraint, string symbol, int sign, List<PossibleTrade> possible, List<Variable> times)
    {
        for (var index = 0; index < possible.Count; index++)
        {
            if (possible[index].Receive.Symbol == symbol)
            {
                constraint.SetCoefficient(times[index], sign * possible[index].ReceiveCount);
            }
        }
    }

    // But entier : le résultat atteint devient une contrainte pour les suivants.
    private static void Reach(Solver solver, List<Term> goal, int milliseconds)
    {
        if (goal.Count == 0)
        {
            return;
        }
        var reached = solver.MakeConstraint(double.NegativeInfinity, Math.Round(Minimize(solver, goal, milliseconds)));
        foreach (var term in goal)
        {
            reached.SetCoefficient(term.Variable, term.Weight);
        }
    }

    private static double Minimize(Solver solver, List<Term> goal, int milliseconds)
    {
        var objective = solver.Objective();
        objective.Clear();
        foreach (var term in goal)
        {
            objective.SetCoefficient(term.Variable, term.Weight);
        }
        objective.SetMinimization();
        solver.SetTimeLimit(milliseconds);
        var status = solver.Solve();
        return status is Solver.ResultStatus.OPTIMAL or Solver.ResultStatus.FEASIBLE
            ? objective.Value()
            : throw new InvalidOperationException($"Échanges non calculés (OR-Tools : {status}).");
    }

    private static int Value(Variable variable) => (int)Math.Round(variable.SolutionValue());

    private sealed record Term(Variable Variable, double Weight);
}
