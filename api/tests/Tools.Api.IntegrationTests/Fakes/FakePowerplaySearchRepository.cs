using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Un seul système connu, « Sol », rendu avec la Puissance cherchée.
public sealed class FakePowerplaySearchRepository : IPowerplaySearchRepository
{
    public Task<GalacticPosition?> FindPosition(string systemName) =>
        Task.FromResult(systemName == "Sol" ? new GalacticPosition(0, 0, 0) : null);

    public Task<SystemPowerplay?> FindByName(string systemName) => Task.FromResult(systemName == "Sol"
        ? new SystemPowerplay(2, "Sol", 0, 0, 0, DateTime.UtcNow, "Stronghold", "Yuri Grom", [], null, null, null, new Dictionary<string, double>(), null)
        : null);

    // Le système à cette position est à Yuri Grom, avec pour seul contact une base où l'on se bat.
    public async Task<OriginSystem?> FindOrigin(PowerplaySearch search, GalacticPosition position) =>
        new((await FindByName("Sol"))!, false, "Thyrrs Hammer");

    public Task<List<SystemPowerplay>> FindNearest(PowerplaySearch search, GalacticPosition from, int limit) =>
        Task.FromResult<List<SystemPowerplay>>(
        [
            new SystemPowerplay(1, "Sol", from.X, from.Y, from.Z, DateTime.UtcNow, search.AcceptedStates[0], search.Power,
                [search.Power], 0.5, 1, 2, new Dictionary<string, double> { ["Yuri Grom"] = 0.1 }, search.AvoidAnarchy),
        ]);
}
