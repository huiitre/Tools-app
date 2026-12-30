using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Realtime.Application.Ports;
using Tools.Api.Modules.EliteDangerous.Eddn.Application;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Infrastructure;

// Envoie le débit d'EDDN aux pages ouvertes, et aussitôt quand l'écoute démarre ou s'arrête. Le flux lui-même n'est jamais transmis.
public sealed class EddnActivityBroadcastService(
    IServiceScopeFactory scopeFactory,
    EddnActivity activity,
    IOptions<EddnOptions> options,
    ILogger<EddnActivityBroadcastService> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan SendInterval = TimeSpan.FromSeconds(5);

    private DateTime lastSentAt;
    private bool lastSentListening;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

        try
        {
            using var timer = new PeriodicTimer(CheckInterval);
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
            var rate = activity.ReadRate(available: true, utcNow);
            if (rate.Listening == lastSentListening && utcNow - lastSentAt < SendInterval) return;

            lastSentAt = utcNow;
            lastSentListening = rate.Listening;

            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IRealtimePublisher>()
                .PublishToTopicAsync(EddnTopic.Topic, EddnTopic.ActivityEvent, rate);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Envoi du débit d'EDDN en échec.");
        }
    }
}
