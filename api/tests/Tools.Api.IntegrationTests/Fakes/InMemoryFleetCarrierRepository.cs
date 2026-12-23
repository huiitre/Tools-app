using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Fleet carriers en mémoire : un par utilisateur et par commandant, comme la contrainte du SQL.
public sealed class InMemoryFleetCarrierRepository : IFleetCarrierRepository
{
    private readonly object gate = new();
    private readonly List<OwnedFleetCarrier> carriers = [];

    public Task<List<FleetCarrier>> FindAllByUserId(long userId)
    {
        lock (gate) return Task.FromResult(carriers.Where(owned => owned.UserId == userId).Select(owned => owned.Carrier).ToList());
    }

    public Task<FleetCarrier> FindOrCreate(long userId, string commanderFid, string commanderName, long carrierId)
    {
        lock (gate)
        {
            var known = carriers.Find(owned => owned.UserId == userId && owned.Carrier.CommanderFid == commanderFid);
            if (known is not null) return Task.FromResult(known.Carrier);

            var created = new FleetCarrier(carriers.Count + 1, commanderFid, carrierId, null, null, null, null, null, null, null, null, null);
            carriers.Add(new OwnedFleetCarrier(userId, created));
            return Task.FromResult(created);
        }
    }

    public Task<FleetCarrier?> Update(long id, long userId, Func<FleetCarrier, FleetCarrier> change)
    {
        lock (gate)
        {
            var index = carriers.FindIndex(owned => owned.UserId == userId && owned.Carrier.Id == id);
            if (index < 0) return Task.FromResult<FleetCarrier?>(null);

            carriers[index] = carriers[index] with { Carrier = change(carriers[index].Carrier) };
            return Task.FromResult<FleetCarrier?>(carriers[index].Carrier);
        }
    }

    public Task<List<OwnedFleetCarrier>> FindAllWithBalance()
    {
        lock (gate) return Task.FromResult(carriers.Where(owned => owned.Carrier is { Finance: not null, Status: not null }).ToList());
    }
}

// Seul système connu : Eototari.
public sealed class FakeSystemPositionSource : ISystemPositionSource
{
    public Task<SystemCoordinates?> Find(long systemAddress, CancellationToken cancellationToken) =>
        Task.FromResult(systemAddress == 2553081219419 ? new SystemCoordinates(-97.96875, -80.21875, -147.34375) : null);
}
