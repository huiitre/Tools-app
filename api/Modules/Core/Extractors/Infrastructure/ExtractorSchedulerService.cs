using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Extractors.Application;
using Tools.Api.Modules.Core.Extractors.Application.Services;

namespace Tools.Api.Modules.Core.Extractors.Infrastructure;

// Une passe par jour à RunHour, heure de Paris : chaque extracteur vérifie ses sources et ne travaille que si l'une a changé.
public sealed class ExtractorSchedulerService(
    IServiceScopeFactory scopeFactory,
    IOptions<ExtractorsOptions> options,
    ILogger<ExtractorSchedulerService> logger) : BackgroundService
{
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Extracteurs désactivés (Extractors:Enabled).");
            return;
        }

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;
                await Task.Delay(NextRun(now, options.Value.RunHour) - now, stoppingToken);
                await RunAllAsync();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application.
        }
        catch (Exception exception)
        {
            // Une exception sortie d'un BackgroundService arrêterait toute l'API : seul le planificateur s'arrête.
            logger.LogError(exception, "Le planificateur des extracteurs s'est arrêté.");
        }
    }

    public static DateTime NextRun(DateTime utcNow, int runHour)
    {
        var today = TimeZoneInfo.ConvertTimeFromUtc(utcNow, Paris).Date;
        var run = TimeZoneInfo.ConvertTimeToUtc(today.AddHours(runHour), Paris);
        return run > utcNow ? run : TimeZoneInfo.ConvertTimeToUtc(today.AddDays(1).AddHours(runHour), Paris);
    }

    // L'échec d'un extracteur n'empêche ni les autres ni les passes suivantes ; le runner a déjà envoyé le mail d'échec.
    private async Task RunAllAsync()
    {
        using var scope = scopeFactory.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<ExtractionRunner>();
        foreach (var code in runner.Codes)
        {
            try
            {
                await runner.Run(code, force: false);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Passe planifiée en échec pour l'extracteur {Extractor}.", code);
            }
        }
    }
}
