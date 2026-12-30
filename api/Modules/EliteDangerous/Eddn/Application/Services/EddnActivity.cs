using Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;
using Tools.Api.Modules.EliteDangerous.Eddn.Domain;

namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Services;

// Activité de l'écoute, en mémoire : écrite par l'écoute, lue par les requêtes HTTP.
public sealed class EddnActivity
{
    private static readonly TimeSpan RateWindow = TimeSpan.FromMinutes(1);

    // Dix minutes de courbe, à un relevé toutes les cinq secondes.
    private const int HistoryLength = 120;

    private readonly Lock gate = new();
    private readonly Queue<DateTime> recentMessages = new();
    private readonly Queue<int> history = new();
    private readonly Dictionary<string, long> receivedByType = [];
    private DateTime? listeningSince;
    private DateTime? lastMessageAt;
    private long received;
    private long ignored;

    public void Start(DateTime utcNow)
    {
        lock (gate) listeningSince = utcNow;
    }

    public void Stop()
    {
        lock (gate) listeningSince = null;
    }

    // Null : message illisible, compté parmi les ignorés.
    public void Record(EddnMessage? message, DateTime utcNow)
    {
        lock (gate)
        {
            received++;
            lastMessageAt = utcNow;
            recentMessages.Enqueue(utcNow);
            ForgetOldMessages(utcNow);

            if (message is not { IsUsable: true })
            {
                ignored++;
                return;
            }

            receivedByType[message.Type] = receivedByType.GetValueOrDefault(message.Type) + 1;
        }
    }

    public EddnStatusView Read(bool available, DateTime utcNow)
    {
        lock (gate)
        {
            ForgetOldMessages(utcNow);
            return new EddnStatusView(
                available,
                listeningSince is not null,
                listeningSince,
                lastMessageAt,
                recentMessages.Count,
                received,
                ignored,
                new Dictionary<string, long>(receivedByType));
        }
    }

    // Ajoute le débit du moment à la courbe.
    public void Sample(DateTime utcNow)
    {
        lock (gate)
        {
            ForgetOldMessages(utcNow);
            history.Enqueue(recentMessages.Count);
            if (history.Count > HistoryLength) history.Dequeue();
        }
    }

    public EddnActivityView ReadRate(bool available, DateTime utcNow)
    {
        lock (gate)
        {
            ForgetOldMessages(utcNow);
            return new EddnActivityView(available, listeningSince is not null, lastMessageAt, recentMessages.Count, [.. history]);
        }
    }

    private void ForgetOldMessages(DateTime utcNow)
    {
        while (recentMessages.TryPeek(out var oldest) && utcNow - oldest > RateWindow) recentMessages.Dequeue();
    }
}
