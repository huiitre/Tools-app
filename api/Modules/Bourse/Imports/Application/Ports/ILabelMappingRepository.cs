namespace Tools.Api.Modules.Bourse.Imports.Application.Ports;

// Libellé d'un titre dans les relevés d'un courtier → instrument, propre à chaque utilisateur.
public interface ILabelMappingRepository
{
    Task<Dictionary<string, long>> FindByUserIdAndBroker(long userId, string broker);
    Task Upsert(long userId, string broker, string label, long instrumentId);
}
