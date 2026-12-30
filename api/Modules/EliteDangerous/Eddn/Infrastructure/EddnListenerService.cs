using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.MessageStreams.Application;
using Tools.Api.Modules.Core.MessageStreams.Application.Ports;
using Tools.Api.Modules.Core.Settings.Application.Services;
using Tools.Api.Modules.Core.Settings.Domain;
using Tools.Api.Modules.EliteDangerous.Eddn.Application;
using Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Infrastructure;

// Écoute EDDN tant que le réglage des administrateurs le permet ; le réglage est relu régulièrement, sans redémarrage.
public sealed class EddnListenerService(
    IMessageStreamListener listener,
    IServiceScopeFactory scopeFactory,
    EddnActivity activity,
    IOptions<EddnOptions> options,
    ILogger<EddnListenerService> logger) : BackgroundService
{
    private static readonly TimeSpan SettingCheckInterval = TimeSpan.FromSeconds(10);

    // EDDN diffuse une vingtaine de messages par seconde : une minute sans rien, c'est une coupure. 1 Mo : 100 fois le plus gros vu.
    private static readonly MessageStreamSource Source = new(
        "tcp://eddn.edcd.io:9500", SilenceLimit: TimeSpan.FromMinutes(1), MaxMessageBytes: 1024 * 1024);

    private bool listeningAllowed;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Écoute d'EDDN désactivée (EliteDangerous:Eddn:Enabled).");
            return;
        }

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                if (await IsListeningAllowed()) await ListenUntilSwitchedOff(stoppingToken);
                else await Task.Delay(SettingCheckInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application.
        }
        catch (Exception exception)
        {
            // Une exception sortie d'un BackgroundService arrêterait toute l'API : seule l'écoute s'arrête.
            logger.LogError(exception, "L'écoute d'EDDN s'est arrêtée.");
        }
    }

    private async Task ListenUntilSwitchedOff(CancellationToken stoppingToken)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        activity.Start(DateTime.UtcNow);
        var listening = listener.Listen(Source, OnMessage, stop.Token);
        try
        {
            do await Task.Delay(SettingCheckInterval, stoppingToken);
            while (await IsListeningAllowed());
            logger.LogInformation("Écoute d'EDDN coupée par le réglage des administrateurs.");
        }
        finally
        {
            await stop.CancelAsync();
            await listening;
            activity.Stop();
        }
    }

    private Task OnMessage(byte[] compressed)
    {
        activity.Record(EddnMessageReader.Read(compressed), DateTime.UtcNow);
        return Task.CompletedTask;
    }

    // Base injoignable : la dernière réponse connue est gardée.
    private async Task<bool> IsListeningAllowed()
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var settings = scope.ServiceProvider.GetRequiredService<SettingReader>();
            listeningAllowed = await settings.GetGlobal(SettingCatalog.EliteDangerous.EddnListening);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Réglage de l'écoute d'EDDN illisible, état inchangé.");
        }

        return listeningAllowed;
    }
}
