using Tools.Api.Modules.Health.WeightLogs.Application.Ports;
using Tools.Api.Modules.Health.WeightLogs.Domain;

namespace Tools.Api.IntegrationTests.Fakes;

// Pesées en mémoire. Reproduit ce que le SQL garantit : filtre sur le propriétaire, tri par date décroissante.
public sealed class InMemoryWeightLogRepository : IWeightLogRepository
{
    private readonly object gate = new();
    private readonly List<(long UserId, WeightLog WeightLog)> weightLogs = [];
    private long nextId = 1;

    public Task<List<WeightLog>> FindAllByUserId(long userId)
    {
        lock (gate)
        {
            return Task.FromResult(weightLogs
                .Where(entry => entry.UserId == userId)
                .Select(entry => entry.WeightLog)
                .OrderByDescending(weightLog => weightLog.LogDate)
                .Select(Copy)
                .ToList());
        }
    }

    public Task<WeightLog?> FindByIdAndUserId(long weightLogId, long userId)
    {
        lock (gate)
        {
            var found = weightLogs.FirstOrDefault(entry => entry.UserId == userId && entry.WeightLog.Id == weightLogId);
            return Task.FromResult(found.WeightLog is null ? null : Copy(found.WeightLog));
        }
    }

    public Task<long> Create(long userId, WeightLog weightLog)
    {
        lock (gate)
        {
            var id = nextId++;
            weightLogs.Add((userId, WeightLog.Rehydrate(id, weightLog.Weight, weightLog.LogDate, weightLog.Notes, weightLog.WaistCm)));
            return Task.FromResult(id);
        }
    }

    public Task<bool> Update(long userId, WeightLog weightLog)
    {
        lock (gate)
        {
            var index = weightLogs.FindIndex(entry => entry.UserId == userId && entry.WeightLog.Id == weightLog.Id);
            if (index < 0) return Task.FromResult(false);

            weightLogs[index] = (userId, Copy(weightLog));
            return Task.FromResult(true);
        }
    }

    public Task<bool> Delete(long weightLogId, long userId)
    {
        lock (gate)
        {
            return Task.FromResult(weightLogs.RemoveAll(entry => entry.UserId == userId && entry.WeightLog.Id == weightLogId) > 0);
        }
    }

    private static WeightLog Copy(WeightLog weightLog) =>
        WeightLog.Rehydrate(weightLog.Id!.Value, weightLog.Weight, weightLog.LogDate, weightLog.Notes, weightLog.WaistCm);
}
