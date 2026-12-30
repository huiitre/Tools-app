using Tools.Api.Modules.EliteDangerous.Eddn.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;

// Compte chaque message puis le donne aux traitements concernés ; un message sans traitement est jeté.
// Singleton, appelé par la seule écoute, un message à la fois.
public sealed class EddnMessageDispatcher(
    EddnActivity activity,
    IServiceScopeFactory scopeFactory,
    ILogger<EddnMessageDispatcher> logger)
{
    // Messages perdus à la suite, par traitement en panne : une base injoignable est signalée une fois, pas à chaque message.
    private readonly Dictionary<string, int> lostInARow = [];

    // Null : message illisible.
    public async Task Dispatch(EddnMessage? message)
    {
        activity.Record(message, DateTime.UtcNow);
        if (message is not { IsUsable: true }) return;

        using var scope = scopeFactory.CreateScope();
        foreach (var handler in scope.ServiceProvider.GetServices<IEddnMessageHandler>())
        {
            if (handler.Handles(message.Type)) await Handle(handler, message);
        }
    }

    // L'échec d'un traitement n'empêche ni les autres ni les messages suivants.
    private async Task Handle(IEddnMessageHandler handler, EddnMessage message)
    {
        var name = handler.GetType().Name;
        try
        {
            await handler.Handle(message);
            if (lostInARow.Remove(name, out var lost))
            {
                logger.LogWarning("Traitement EDDN {Handler} rétabli, {Lost} message(s) perdu(s).", name, lost);
            }
        }
        catch (Exception exception)
        {
            var lost = lostInARow[name] = lostInARow.GetValueOrDefault(name) + 1;
            if (lost == 1) logger.LogError(exception, "Traitement EDDN {Handler} en échec sur un message {Type}.", name, message.Type);
        }
    }
}
