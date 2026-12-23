using Tools.Api.Modules.EliteDangerous.Engineering.Domain;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Application.Ports;

public interface ICommanderEngineeringRepository
{
    Task<List<CommanderEngineering>> FindAllByUserId(long userId);

    // Crée le commandant au besoin, puis applique le changement sous verrou.
    Task<CommanderEngineering> Update(
        long userId, string commanderFid, string commanderName, Func<CommanderEngineering, CommanderEngineering> change);
}
