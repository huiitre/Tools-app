using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

// Meilleurs échanges, dans cet ordre : le plus de travaux prêts, le moins à farmer (en valeur chez le courtier, puis en unités), la liste déjà montrée, les stocks pleins donnés d'abord.
public interface ITradePlanner
{
    TradePlan Plan(TradeProblem problem);
}
