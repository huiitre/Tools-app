using Tools.Api.Modules.Core.Notifications.Application;
using Tools.Api.Modules.Core.Notifications.Application.Services;
using Tools.Api.Modules.Dofus.Almanax.Application.Ports;
using Tools.Api.Modules.Dofus.Almanax.Domain;

namespace Tools.Api.Modules.Dofus.Almanax.Application.Services;

// Prévient les abonnés de l'almanax du jour (date UTC). Pas un use case : le planificateur l'appelle sans utilisateur.
public sealed class AlmanaxSubscriptionNotifier(
    IAlmanaxReader almanaxReader,
    IAlmanaxSubscriptionRepository subscriptionRepository,
    NotificationService notificationService,
    ILogger<AlmanaxSubscriptionNotifier> logger)
{
    public async Task ProcessToday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var almanax = AlmanaxCalendar.BestFor(today, await almanaxReader.FindAll());
        if (almanax is null)
        {
            logger.LogInformation("Aucun almanax le {Date}, aucune notification.", today);
            return;
        }

        var userIds = await subscriptionRepository.FindUserIds(almanax.Id);
        logger.LogInformation("Almanax « {Name} » ({Id}) : {Count} abonné(s) à prévenir.", almanax.Name, almanax.Id, userIds.Count);

        foreach (var userId in userIds)
        {
            try
            {
                await notificationService.Send(SendNotificationCommand.ForUser(userId, "Almanax - " + almanax.Name, almanax.Description, NotificationType.Info));
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification d'almanax non envoyée à l'utilisateur {UserId}.", userId);
            }
        }
    }
}
