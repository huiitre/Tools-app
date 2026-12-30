using Tools.Api.Modules.EliteDangerous.Powerplay.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.Powerplay.Infrastructure;

// Nettoyage des vieux relevés Powerplay, au démarrage puis chaque jour.
public sealed class PowerplayCleanupService(
    IServiceScopeFactory scopeFactory,
    ILogger<PowerplayCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var timer = new PeriodicTimer(Interval);
            do await Clean();
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application.
        }
    }

    // Une passe en échec est journalisée et n'arrête pas les suivantes.
    private async Task Clean()
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var deleted = await scope.ServiceProvider.GetRequiredService<PowerplayCleaner>().Clean(DateTime.UtcNow);
            logger.LogInformation("Vieux relevés Powerplay supprimés : {Count}.", deleted);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec du nettoyage des relevés Powerplay.");
        }
    }
}
