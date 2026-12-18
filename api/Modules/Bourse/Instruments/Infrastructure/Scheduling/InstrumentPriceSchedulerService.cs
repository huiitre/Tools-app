using Tools.Api.Modules.Bourse.Instruments.Application.Services;

namespace Tools.Api.Modules.Bourse.Instruments.Infrastructure.Scheduling;

// Met à jour les cours de tous les instruments utilisés, toutes les 30 minutes : le cours du jour
// suit la séance avec le retard de la source, puis se fige à la clôture.
//
// Résout le synchroniseur, jamais un use case : aucun utilisateur n'est authentifié sur ce thread.
public sealed class InstrumentPriceSchedulerService(
    IServiceScopeFactory scopeFactory,
    IHostEnvironment environment,
    ILogger<InstrumentPriceSchedulerService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // En développement, « dotnet watch » relance le process à chaque sauvegarde : pas de
            // passage au démarrage, seulement à intervalle.
            if (!environment.IsDevelopment()) await RunAsync(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(Interval, stoppingToken);
                await RunAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt propre de l'application.
        }
        catch (Exception exception)
        {
            // BackgroundService avale une exception qui sort d'ExecuteAsync : sans ce catch, la
            // mise à jour s'arrêterait sans laisser de trace.
            logger.LogError(exception, "InstrumentPriceSchedulerService s'est arrêté suite à une erreur inattendue.");
        }
    }

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<InstrumentPriceSynchronizer>().SyncAllInUse(stoppingToken);
    }
}
