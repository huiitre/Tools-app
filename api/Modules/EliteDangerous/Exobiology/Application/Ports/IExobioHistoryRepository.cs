using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Views;
using Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

namespace Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;

// Chaque méthode enregistre ou renomme le commandant, ignore les lignes déjà enregistrées et renvoie le nombre de
// lignes ajoutées.
public interface IExobioHistoryRepository
{
    Task<int> SaveSamples(long userId, Commander commander, IReadOnlyList<ExobioSample> samples);
    Task<int> SaveSales(long userId, Commander commander, IReadOnlyList<ExobioSale> sales);
    Task<ExobioHistoryView> FindHistory(long userId, DateTime from, DateTime to);
    Task<int> SaveDeaths(long userId, Commander commander, IReadOnlyList<ExobioDeath> deaths);
}
