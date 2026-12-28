using Tools.Api.Modules.EliteDangerous.Commanders.Domain;

namespace Tools.Api.Modules.EliteDangerous.Commanders.Application.Ports;

public interface ICommanderStateRepository
{
    Task<List<CommanderState>> FindAllByUserId(long userId);

    // Crée le commandant au besoin, puis applique le changement sous verrou.
    Task<CommanderState> Update(
        long userId, string commanderFid, string commanderName, Func<CommanderState, CommanderState> change);
}
