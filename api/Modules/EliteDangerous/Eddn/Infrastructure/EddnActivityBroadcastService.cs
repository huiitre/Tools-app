using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Realtime.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Application;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Infrastructure;

// Relève le débit d'EDDN et l'envoie aux pages ouvertes. Le flux lui-même n'est jamais transmis.
public sealed class EddnActivityBroadcastService(
    IServiceScopeFactory scopeFactory,
    EddnActivity activity,
    IOptions<EddnOptions> options,
    ILogger<EddnActivityBroadcastService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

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
            var utcNow = DateTime.UtcNow;
            activity.Sample(utcNow);

            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRealtimePublisher>()
                .PublishToTopicAsync(EddnTopic.Topic, EddnTopic.ActivityEvent, activity.ReadRate(available: true, utcNow));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Envoi du débit d'EDDN en échec.");
        }
    }
}
