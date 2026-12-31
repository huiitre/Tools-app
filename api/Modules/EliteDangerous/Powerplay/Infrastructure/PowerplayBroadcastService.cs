using Tools.Api.Modules.Core.Realtime.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;
using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Views;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;

// Envoie aux pages ouvertes les systèmes relevés sur EDDN, regroupés toutes les quelques secondes.
public sealed class PowerplayBroadcastService(
    IServiceScopeFactory scopeFactory,
    PowerplayChanges changes,
    ILogger<PowerplayBroadcastService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var timer = new PeriodicTimer(Interval);
            while (await timer.WaitForNextTickAsync(stoppingToken)) await Broadcast();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application.
        }
    }

    private async Task Broadcast()
    {
        try
        {
            var systems = changes.TakeAll().Select(PowerplaySystemView.From).ToList();
            if (systems.Count == 0) return;

            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRealtimePublisher>()
                .PublishToTopicAsync(PowerplayTopic.Topic, PowerplayTopic.ChangedEvent, systems);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Envoi des changements de Powerplay en échec.");
        }
    }
}
