using Tools.Api.Modules.Health.WeightLogs.Domain;

namespace Tools.Api.Modules.Health.WeightLogs.Application.Ports;

// Chaque méthode porte le userId : la pesée d'un autre est introuvable, jamais modifiable.
public interface IWeightLogRepository
{
    // Les plus récentes d'abord.
    Task<List<WeightLog>> FindAllByUserId(long userId);
    Task<WeightLog?> FindByIdAndUserId(long weightLogId, long userId);

    Task<long> Create(long userId, WeightLog weightLog);
    Task<bool> Update(long userId, WeightLog weightLog);
    Task<bool> Delete(long weightLogId, long userId);
}
