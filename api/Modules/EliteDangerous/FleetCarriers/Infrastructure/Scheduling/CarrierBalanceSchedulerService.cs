using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Infrastructure.Scheduling;

// Chaque jeudi à midi, heure de Paris : l'entretien de la semaine (7 h UTC) est déjà prélevé. Sans rattrapage au
// démarrage : un redéploiement renverrait les alertes.
public sealed class CarrierBalanceSchedulerService(
    IServiceScopeFactory scopeFactory,
    ILogger<CarrierBalanceSchedulerService> logger) : BackgroundService
{
    private const DayOfWeek RunDay = DayOfWeek.Thursday;
    private const int RunHour = 12;
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;
                await Task.Delay(NextRun(now) - now, stoppingToken);
                await RunAsync();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Arrêt de l'application.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Le planificateur des alertes de solde du fleet carrier s'est arrêté.");
        }
    }

    public static DateTime NextRun(DateTime utcNow)
    {
        var today = TimeZoneInfo.ConvertTimeFromUtc(utcNow, Paris).Date;
        var thursday = today.AddDays(((int)RunDay - (int)today.DayOfWeek + 7) % 7);
        var run = ToUtc(thursday);
        return run > utcNow ? run : ToUtc(thursday.AddDays(7));
    }

    private static DateTime ToUtc(DateTime parisDay) => TimeZoneInfo.ConvertTimeToUtc(parisDay.AddHours(RunHour), Paris);

    // Une passe en échec est journalisée et n'arrête pas les suivantes.
    private async Task RunAsync()
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<CarrierBalanceNotifier>().NotifyLowBalances(DateTime.UtcNow);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de la vérification hebdomadaire des soldes de fleet carrier.");
        }
    }
}
