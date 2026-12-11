using Tools.Api.Modules.Dofus.Almanax.Application.Services;

namespace Tools.Api.Modules.Dofus.Almanax.Infrastructure.Scheduling;

// Chaque jour à 6 h UTC, comme le cron du Java, sans rattrapage au démarrage : un redéploiement renverrait les notifications.
public sealed class AlmanaxNotificationSchedulerService(
    IServiceScopeFactory scopeFactory,
    ILogger<AlmanaxNotificationSchedulerService> logger) : BackgroundService
{
    private static readonly TimeOnly DailyRunTime = new(6, 0);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(DelayUntilNextRun(), stoppingToken);
                await RunAsync();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Le planificateur des notifications d'almanax s'est arrêté.");
        }
    }

    private static TimeSpan DelayUntilNextRun()
    {
        var now = DateTime.UtcNow;
        var next = now.Date.Add(DailyRunTime.ToTimeSpan());
        return next <= now ? next.AddDays(1) - now : next - now;
    }

    // Une passe en échec est journalisée et n'arrête pas les suivantes.
    private async Task RunAsync()
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AlmanaxSubscriptionNotifier>().ProcessToday();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de la passe quotidienne des notifications d'almanax.");
        }
    }
}
