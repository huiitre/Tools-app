using Tools.Api.Modules.Core.GameServers.Application.Ports.Games;
using Tools.Api.Modules.Core.GameServers.Application.Ports.Polling;
using Tools.Api.Modules.Core.GameServers.Application.Services;
using Tools.Api.Modules.Core.Realtime.Application.Ports;

namespace Tools.Api.Modules.Core.GameServers.Application.Usecases;

// Orchestration du poll hors HTTP. Une panne d'un serveur est isolée : les autres cibles sont
// toujours interrogées pendant le même passage.
//
// Écrit à deux endroits, le temps de la transition vers le push WebSocket (voir la mémoire projet
// GameServers → push WebSocket) : la base (comme avant, pour la home actuelle qui la relit encore)
// et le nouvel état en mémoire (IGameServerLiveStateStore), destiné au push et à une lecture
// immédiate sans attendre le prochain tick (voir GetGameServersLiveStateUseCase). La base
// disparaîtra de cette boucle une fois le front basculé sur le WebSocket ; elle n'est pas retirée
// maintenant pour ne rien casser en cours de route.
public sealed class PollGameServersUseCase(
    IGameServerPollingRepository gameServerPollingRepository,
    IGameServerLiveStateStore liveStateStore,
    IRealtimePublisher realtimePublisher,
    GameServerPoller gameServerPoller)
{
    public async Task Execute(CancellationToken cancellationToken)
    {
        var gameServers = await gameServerPollingRepository.FindAllForPollingAsync();

        // En parallèle plutôt qu'en séquence : avec un timeout de 4s par serveur, une boucle
        // séquentielle ferait grimper la durée d'un passage avec le nombre de serveurs, dépassant
        // l'intervalle de 10s entre deux passages. En parallèle, un passage complet est borné à
        // ~4s quel que soit le nombre de serveurs.
        await Task.WhenAll(gameServers.Select(gameServer => gameServerPoller.PollOneAsync(gameServer, cancellationToken)));

        // Un seul message par tick avec l'état de tous les serveurs, pas un par serveur : une vue
        // cohérente d'un coup côté front plutôt que des mises à jour qui arrivent en ordre dispersé
        // sur la fenêtre de ~4s du passage.
        await realtimePublisher.PublishToAllAsync(GameServerPoller.LiveUpdatedEvent, liveStateStore.GetAll());
    }
}
