using NetMQ;
using NetMQ.Sockets;
using Tools.Api.Modules.Core.MessageStreams.Application;
using Tools.Api.Modules.Core.MessageStreams.Application.Ports;

namespace Tools.Api.Modules.Core.MessageStreams.Infrastructure;

// Flux ZeroMQ (abonnement à un diffuseur). Aucun rattrapage : un message diffusé pendant une coupure est perdu.
public sealed class NetMqMessageStreamListener(ILogger<NetMqMessageStreamListener> logger) : IMessageStreamListener
{
    // Délai entre deux vérifications de l'arrêt et du silence.
    private static readonly TimeSpan ReceiveTimeout = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    // Thread réservé : la réception NetMQ est bloquante et monopoliserait un thread des requêtes HTTP.
    public Task Listen(MessageStreamSource source, Func<byte[], Task> onMessage, CancellationToken cancellationToken) =>
        Task.Factory.StartNew(
            () => Run(source, onMessage, cancellationToken),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);

    private void Run(MessageStreamSource source, Func<byte[], Task> onMessage, CancellationToken cancellationToken)
    {
        // Une panne est signalée à son début et à sa fin, pas à chaque nouvel essai.
        DateTime? outageSince = null;
        logger.LogInformation("Écoute de {Address}.", source.Address);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                ReceiveUntilSilence(source, OnReceived, cancellationToken);
                if (cancellationToken.IsCancellationRequested) return;

                if (outageSince is null)
                {
                    logger.LogWarning("Aucun message de {Address} depuis {Silence}, reconnexion.", source.Address, source.SilenceLimit);
                    outageSince = DateTime.UtcNow - source.SilenceLimit;
                }
            }
            catch (Exception exception)
            {
                if (outageSince is null)
                {
                    logger.LogError(
                        exception, "Écoute de {Address} interrompue, nouvel essai toutes les {Delay}.", source.Address, RetryDelay);
                    outageSince = DateTime.UtcNow;
                }

                cancellationToken.WaitHandle.WaitOne(RetryDelay);
            }
        }

        void OnReceived(byte[] message)
        {
            if (outageSince is not null)
            {
                logger.LogWarning(
                    "Écoute de {Address} rétablie après {Outage} sans message.", source.Address, DateTime.UtcNow - outageSince.Value);
                outageSince = null;
            }

            Deliver(source, message, onMessage);
        }
    }

    // Une connexion coupée par le réseau ne lève aucune erreur : seul le silence la révèle.
    private static void ReceiveUntilSilence(
        MessageStreamSource source, Action<byte[]> onReceived, CancellationToken cancellationToken)
    {
        using var socket = new SubscriberSocket();
        socket.Options.MaxMsgSize = source.MaxMessageBytes;
        socket.Connect(source.Address);
        socket.SubscribeToAnyTopic();

        var lastMessageAt = Environment.TickCount64;
        List<byte[]> frames = [];

        while (!cancellationToken.IsCancellationRequested)
        {
            if (socket.TryReceiveMultipartBytes(ReceiveTimeout, ref frames))
            {
                lastMessageAt = Environment.TickCount64;
                onReceived(frames[0]);
            }
            else if (Environment.TickCount64 - lastMessageAt > source.SilenceLimit.TotalMilliseconds)
            {
                return;
            }
        }
    }

    // Un message dont le traitement échoue est journalisé et n'arrête pas l'écoute.
    private void Deliver(MessageStreamSource source, byte[] message, Func<byte[], Task> onMessage)
    {
        try
        {
            onMessage(message).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Traitement d'un message de {Address} en échec.", source.Address);
        }
    }
}
