using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Exobiology.Application.Views;
using Tools.Api.Modules.EliteDangerous.Exobiology.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Historique d'exobiologie en mémoire. Reproduit les clés uniques du SQL : une ligne déjà connue est ignorée.
public sealed class InMemoryExobioHistoryRepository : IExobioHistoryRepository
{
    private readonly object gate = new();
    private readonly HashSet<object> keys = [];

    public Task<int> SaveSamples(long userId, Commander commander, IReadOnlyList<ExobioSample> samples) =>
        Add(samples.Select(sample => (object)(userId, commander.Fid, sample.SampledAt, sample.ScanType,
            sample.SystemAddress, sample.BodyId, sample.Species.SpeciesSymbol)));

    public Task<int> SaveSales(long userId, Commander commander, IReadOnlyList<ExobioSale> sales) =>
        Add(sales.Select(sale => (object)("sale", userId, commander.Fid, sale.SoldAt, sale.MarketId, sale.LineIndex)));

    public Task<int> SaveDeaths(long userId, Commander commander, IReadOnlyList<ExobioDeath> deaths) =>
        Add(deaths.Select(death => (object)("death", userId, commander.Fid, death.DiedAt)));

    // Lecture couverte par le SQL réel : la fausse base ne garde que les clés.
    public Task<ExobioHistoryView> FindHistory(long userId, DateTime from, DateTime to) =>
        Task.FromResult(new ExobioHistoryView([], [], []));

    private Task<int> Add(IEnumerable<object> rowKeys)
    {
        lock (gate)
        {
            return Task.FromResult(rowKeys.Count(keys.Add));
        }
    }
}
