using System.Globalization;
using Tools.Api.Modules.Core.Notifications.Application;
using Tools.Api.Modules.Core.Notifications.Application.Services;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Ports;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;
using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Services;

// Prévient les propriétaires dont la banque du carrier passe sous leur seuil. Pas un use case : le planificateur
// l'appelle sans utilisateur.
public sealed class CarrierBalanceNotifier(
    IFleetCarrierRepository fleetCarrierRepository,
    FleetCarrierSettingsReader settingsReader,
    NotificationService notificationService,
    ILogger<CarrierBalanceNotifier> logger)
{
    private const string NotificationMetadata = """{"route": "elite_dangerous_fleet_carrier"}""";
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    // Retourne le nombre de notifications envoyées.
    public async Task<int> NotifyLowBalances(DateTime now)
    {
        var sent = 0;
        foreach (var owned in await fleetCarrierRepository.FindAllWithBalance())
        {
            try
            {
                var settings = await settingsReader.For(owned.UserId);
                if (!settings.BalanceAlertEnabled) continue;

                var carrier = FleetCarrierView.From(owned.Carrier, settings.BalanceThresholdMonths, now);
                if (carrier.Balance is not { BelowThreshold: true } balance) continue;

                await notificationService.Send(SendNotificationCommand.ForUser(
                    owned.UserId,
                    $"Fleet carrier {carrier.Name ?? carrier.Callsign} : solde bas",
                    $"Environ {Covered(balance)} d'entretien en banque, sous ton seuil de {settings.BalanceThresholdMonths} mois. " +
                    $"Solde estimé : {balance.EstimatedBalance.ToString("N0", French)} cr, entretien : {balance.WeeklyUpkeep.ToString("N0", French)} cr par semaine.",
                    NotificationType.Warning,
                    NotificationMetadata));
                sent++;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Alerte de solde du fleet carrier {CarrierId} non envoyée.", owned.Carrier.Id);
            }
        }

        logger.LogInformation("Soldes de fleet carrier vérifiés : {Count} alerte(s) envoyée(s).", sent);
        return sent;
    }

    private static string Covered(BalanceProjection balance)
    {
        var weeks = $"{balance.WeeksCovered} semaine{(balance.WeeksCovered > 1 ? "s" : "")}";
        return balance.CoveredDuration is { } duration ? $"{weeks} ({duration})" : weeks;
    }
}
