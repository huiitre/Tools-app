using System.Collections.Concurrent;
using System.Text;
using Microsoft.Extensions.Logging;
using NetMQ;
using NetMQ.Sockets;
using Tools.Api.Modules.Core.MessageStreams.Application;
using Tools.Api.Modules.Core.MessageStreams.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Core.MessageStreams;

// Contre un vrai diffuseur ZeroMQ, en local.
public sealed class NetMqMessageStreamListenerTests
{
    private readonly ConcurrentQueue<string> received = new();
    private readonly RecordingLogger logger = new();

    // Diffuse jusqu'à réception : un abonné ne reçoit rien tant que sa connexion n'est pas établie.
    private async Task PublishUntilReceived(PublisherSocket publisher, string message)
    {
        for (var attempt = 0; attempt < 100 && !received.Contains(message); attempt++)
        {
            publisher.SendFrame(message);
            await Task.Delay(100);
        }

        Assert.Contains(message, received);
    }

    [Fact]
    public async Task L_ecoute_survit_a_une_erreur_et_a_un_silence_puis_s_arrete()
    {
        using var publisher = new PublisherSocket();
        var port = publisher.BindRandomPort("tcp://127.0.0.1");
        using var stop = new CancellationTokenSource();
        var source = new MessageStreamSource($"tcp://127.0.0.1:{port}", TimeSpan.FromSeconds(1), 1024);

        var listening = new NetMqMessageStreamListener(logger).Listen(
            source,
            message =>
            {
                received.Enqueue(Encoding.UTF8.GetString(message));
                return received.Count == 1 ? throw new InvalidOperationException("traitement en échec") : Task.CompletedTask;
            },
            stop.Token);

        await PublishUntilReceived(publisher, "premier");
        await PublishUntilReceived(publisher, "après l'erreur");
        await Task.Delay(TimeSpan.FromSeconds(3.5));
        await PublishUntilReceived(publisher, "après le silence");

        await stop.CancelAsync();
        await listening.WaitAsync(TimeSpan.FromSeconds(3));

        // Plusieurs reconnexions pendant le silence, mais une seule annonce de panne et une seule de reprise.
        Assert.Single(logger.Messages, message => message.StartsWith("Aucun message", StringComparison.Ordinal));
        Assert.Single(logger.Messages, message => message.Contains("rétablie", StringComparison.Ordinal));
    }

    private sealed class RecordingLogger : ILogger<NetMqMessageStreamListener>
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Enqueue(formatter(state, exception));
    }
}
