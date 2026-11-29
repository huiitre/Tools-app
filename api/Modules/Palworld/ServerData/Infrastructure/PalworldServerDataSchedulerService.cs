using Microsoft.Extensions.Options;
using Tools.Api.Modules.Palworld.ServerData.Application.Services;

namespace Tools.Api.Modules.Palworld.ServerData.Infrastructure;

// Importe les snapshots serveur au démarrage, puis toutes les `IntervalSeconds` après la fin du
// passage précédent : deux passages ne se chevauchent jamais.
//
// Résout l'importeur, jamais ImportServerSnapshotsUseCase : un SecuredUseCase ne se construit pas
// sans utilisateur identifié. Un scope est créé à chaque passage pour les services scoped.
public sealed class PalworldServerDataSchedulerService(
    IServiceScopeFactory scopeFactory,
    IOptions<PalworldOptions> options,
    ILogger<PalworldServerDataSchedulerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value.ServerData;
        if (!settings.Enabled)
        {
            logger.LogInformation("Import des snapshots Palworld désactivé (Palworld:ServerData:Enabled).");
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Max(1, settings.IntervalSeconds));
        logger.LogInformation(
            "Import des snapshots Palworld actif : {Path}, toutes les {Interval}.", settings.Path, interval);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await RunAsync();
                await Task.Delay(interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt propre de l'application.
        }
    }

    private async Task RunAsync()
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var importer = scope.ServiceProvider.GetRequiredService<ServerSnapshotImporter>();
            await importer.Run();
        }
        catch (Exception exception)
        {
            // Une erreur d'un passage ne doit jamais arrêter les suivants.
            logger.LogError(exception, "Échec du passage d'import des snapshots Palworld.");
        }
    }
}
