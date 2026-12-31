using Tools.Api.Modules.Core.Realtime.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Views;
using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Services;

// Import en tâche de fond, un seul à la fois. L'avancement est gardé en mémoire et envoyé aux pages ouvertes.
public sealed class SpanshImportRunner(
    IServiceScopeFactory scopeFactory,
    IHostApplicationLifetime application,
    ILogger<SpanshImportRunner> logger)
{
    private static readonly TimeSpan PublishInterval = TimeSpan.FromSeconds(1);

    private readonly Lock gate = new();
    private CancellationTokenSource? cancellation;
    private volatile SpanshImport? current;

    // Null : aucun import en cours.
    public SpanshImport? Current => current;

    // Null : un import est déjà en cours.
    public async Task<SpanshImport?> Start(long userId, int maxAgeDays)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(application.ApplicationStopping);
        lock (gate)
        {
            if (cancellation is not null) return null;
            cancellation = source;
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var import = await scope.ServiceProvider.GetRequiredService<ISpanshImportRepository>().Add(DateTime.UtcNow, userId, maxAgeDays);
            current = import;
            _ = Task.Run(() => Run(import, source.Token), CancellationToken.None);
            return import;
        }
        catch
        {
            Release();
            throw;
        }
    }

    public void Cancel()
    {
        lock (gate) cancellation?.Cancel();
    }

    private async Task Run(SpanshImport import, CancellationToken cancellationToken)
    {
        var status = SpanshImportStatus.Failed;
        try
        {
            await ImportAll(import, cancellationToken);
            status = SpanshImportStatus.Completed;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            status = application.ApplicationStopping.IsCancellationRequested
                ? SpanshImportStatus.Interrupted
                : SpanshImportStatus.Cancelled;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Import Spansh en échec.");
        }

        await Finish(status);
    }

    private async Task ImportAll(SpanshImport import, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var importer = scope.ServiceProvider.GetRequiredService<SystemImporter>();
        var publisher = scope.ServiceProvider.GetRequiredService<IRealtimePublisher>();
        DateTime? oldest = import.MaxAgeDays == 0 ? null : import.StartedAt.AddDays(-import.MaxAgeDays);
        var lastPublishedAt = import.StartedAt;

        await using var galaxy = await scope.ServiceProvider.GetRequiredService<IPopulatedGalaxySource>().Open(cancellationToken);
        await foreach (var system in galaxy.ReadSystems(cancellationToken))
        {
            var utcNow = DateTime.UtcNow;
            var result = await importer.Import(system, oldest, utcNow);
            import = import with
            {
                Progress = galaxy.Progress,
                PowerplaySaved = import.PowerplaySaved + result.PowerplaySaved,
                MarketsSaved = import.MarketsSaved + result.MarketsSaved,
                Skipped = import.Skipped + result.Skipped,
            };
            current = import;

            if (utcNow - lastPublishedAt < PublishInterval) continue;
            lastPublishedAt = utcNow;
            await Publish(publisher, import);
        }
    }

    private async Task Finish(SpanshImportStatus status)
    {
        var import = current! with { Status = status, FinishedAt = DateTime.UtcNow };
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ISpanshImportRepository>().SaveResult(import);
            Release();
            await Publish(scope.ServiceProvider.GetRequiredService<IRealtimePublisher>(), import);
            logger.LogInformation(
                "Import Spansh {Status} en {Elapsed} : {Powerplay} Powerplay, {Markets} marchés, {Skipped} ignorés.",
                import.Status, import.Elapsed(DateTime.UtcNow), import.PowerplaySaved, import.MarketsSaved, import.Skipped);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Bilan de l'import Spansh non enregistré.");
            Release();
        }
    }

    private static Task Publish(IRealtimePublisher publisher, SpanshImport import) => publisher.PublishToTopicAsync(
        SpanshImportTopic.Topic, SpanshImportTopic.ProgressEvent, SpanshImportView.From(import, DateTime.UtcNow));

    private void Release()
    {
        lock (gate)
        {
            current = null;
            cancellation?.Dispose();
            cancellation = null;
        }
    }
}
