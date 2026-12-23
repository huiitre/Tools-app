using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Access.Application.Ports;
using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Application.Ports;
using Tools.Api.Modules.Core.Extractors.Domain;
using Tools.Api.Modules.Core.Mail.Application;
using Tools.Api.Modules.Core.Mail.Application.Services;
using Tools.Api.Modules.Core.Notifications.Application;
using Tools.Api.Modules.Core.Notifications.Application.Services;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Extractors.Application.Services;

// Lance un extracteur si l'une de ses sources a changé, écrit ses fichiers, puis prévient par mail et notification.
// Pas un use case sécurisé : la tâche planifiée l'appelle sans utilisateur, la route passe par RunExtractorUseCase.
public sealed class ExtractionRunner(
    IEnumerable<IGameExtractor> extractors,
    IEnumerable<IExtractorSync> syncs,
    IExtractorOutputStore outputStore,
    IModuleRepository moduleRepository,
    MailService mailService,
    NotificationService notificationService,
    IOptions<ExtractorsOptions> options,
    IOptions<AppOptions> appOptions,
    ILogger<ExtractionRunner> logger)
{
    // Une passe planifiée et un lancement manuel n'écrivent jamais en même temps dans les assets.
    private static readonly SemaphoreSlim SingleRun = new(1, 1);

    public IReadOnlyList<ExtractorCode> Codes => [.. extractors.Select(extractor => extractor.Code)];

    public async Task<ExtractionReport> Run(ExtractorCode code, bool force)
    {
        // Les assets sont partagés entre QA et prod : un environnement coupé n'écrit jamais, même à la main.
        if (!options.Value.Enabled)
        {
            throw AppException.Unavailable("EXTRACTORS_DISABLED", "Les extracteurs sont désactivés sur cet environnement.");
        }

        var extractor = extractors.FirstOrDefault(candidate => candidate.Code == code)
            ?? throw AppException.NotFound("EXTRACTOR_NOT_FOUND", $"Aucun extracteur {code.ToCode()}.");

        await SingleRun.WaitAsync();
        try
        {
            var report = await Extract(extractor, force);
            if (report.Outcome == ExtractionOutcome.Updated)
            {
                report = report with { Sync = await RunSync(extractor.Code) };
            }
            logger.LogInformation(
                "Extracteur {Extractor} : {Outcome}, sources changées : {Sources}",
                report.Extractor, report.Outcome, string.Join(", ", report.ChangedSources));
            if (report.Outcome != ExtractionOutcome.Unchanged)
            {
                await SendMail(report);
            }
            if (report.ShouldNotify)
            {
                await Notify(extractor, report);
            }
            return report;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de l'extracteur {Extractor}.", code.ToCode());
            await SendFailureMail(code, exception);
            throw;
        }
        finally
        {
            SingleRun.Release();
        }
    }

    private async Task<ExtractionReport> Extract(IGameExtractor extractor, bool force)
    {
        var name = extractor.Code.ToCode();
        var versions = await extractor.ReadSourceVersions();
        var manifest = await outputStore.ReadManifest(extractor.AssetsFolder);
        var changed = force || manifest is null
            ? [.. versions.Select(version => version.Code)]
            : manifest.ChangedSources(versions);

        if (changed.Count == 0)
        {
            return new ExtractionReport(name, ExtractionOutcome.Unchanged, [], manifest!.Outputs, []);
        }

        var extraction = await extractor.Extract(changed);
        var outputs = extraction.Files
            .Select(file => new OutputFile(file.Name, Convert.ToHexStringLower(SHA256.HashData(file.Content))))
            .ToList();

        foreach (var source in extraction.Sources)
        {
            await outputStore.ReplaceSource(extractor.AssetsFolder, source);
        }

        // Le manifeste est réécrit même si les fichiers sont identiques : les nouvelles versions de sources y sont notées.
        await outputStore.Write(
            extractor.AssetsFolder,
            extraction.Files,
            new ExtractorManifest(name, DateTime.UtcNow, versions, outputs));

        // Forcer relance l'extraction, mais n'annonce une mise à jour que si les fichiers ont vraiment changé.
        var outcome = manifest is not null && manifest.HasSameOutputs(outputs)
            ? ExtractionOutcome.OutputUnchanged
            : ExtractionOutcome.Updated;
        return new ExtractionReport(name, outcome, changed, outputs, extraction.Warnings);
    }

    // Fichiers déjà écrits : un échec de synchro est signalé dans le rapport, sans annuler l'extraction.
    private async Task<SyncResult?> RunSync(ExtractorCode code)
    {
        var sync = syncs.FirstOrDefault(candidate => candidate.Code == code);
        if (sync is null)
        {
            return null;
        }
        try
        {
            return new SyncResult(true, await sync.Sync());
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de la synchro après l'extracteur {Extractor}.", code.ToCode());
            return new SyncResult(false, exception.Message);
        }
    }

    private Task SendMail(ExtractionReport report)
    {
        var (status, title) = report.Outcome == ExtractionOutcome.Updated
            ? (ReportStatus.Success, $"Données {report.Extractor} mises à jour")
            : (ReportStatus.Info, $"Sources {report.Extractor} modifiées, données identiques");
        if (report.Warnings.Count > 0)
        {
            status = ReportStatus.Warning;
        }
        if (report.Sync is { Succeeded: false })
        {
            status = ReportStatus.Error;
        }
        List<ReportField> fields =
        [
            new ReportField("Extracteur", report.Extractor),
            new ReportField("Résultat", report.Outcome.ToString()),
            new ReportField("Sources changées", string.Join(", ", report.ChangedSources))
        ];
        if (report.Sync is not null)
        {
            fields.Add(new ReportField("Synchro", (report.Sync.Succeeded ? "OK : " : "ÉCHEC : ") + report.Sync.Summary));
        }
        return TrySendReport(new ReportMail(
            $"[Tools][EXTRACT] {report.Extractor} : {report.Outcome}",
            status,
            title,
            fields,
            [
                new ReportSection("Fichiers produits", [.. report.Files.Select(file => $"{file.File} ({file.Sha256[..12]})")]),
                new ReportSection($"Points à relire ({report.Warnings.Count})", report.Warnings)
            ]));
    }

    private Task SendFailureMail(ExtractorCode code, Exception exception) =>
        TrySendReport(new ReportMail(
            $"[Tools][EXTRACT][ERROR] {code.ToCode()} : échec",
            ReportStatus.Error,
            $"Échec de l'extracteur {code.ToCode()}",
            [new ReportField("Extracteur", code.ToCode()), new ReportField("Erreur", exception.Message)],
            [new ReportSection("Trace", exception.ToString().Split('\n'), Preformatted: true)]));

    // Un mail perdu ne doit pas faire échouer une extraction déjà écrite.
    private async Task TrySendReport(ReportMail report)
    {
        var to = appOptions.Value.ReportMailTo;
        if (string.IsNullOrWhiteSpace(to))
        {
            logger.LogWarning("ReportMailTo vide, rapport non envoyé : {Subject}", report.Subject);
            return;
        }
        try
        {
            await mailService.SendReport([to], report);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Échec de l'envoi du rapport d'extraction : {Subject}", report.Subject);
        }
    }

    private async Task Notify(IGameExtractor extractor, ExtractionReport report)
    {
        var moduleCode = extractor.Module.ToCode();
        var module = (await moduleRepository.FindAllAsync())
            .FirstOrDefault(candidate => string.Equals(candidate.Code, moduleCode, StringComparison.OrdinalIgnoreCase));
        if (module is null)
        {
            logger.LogWarning("Module {Module} introuvable, notification d'extraction non envoyée.", moduleCode);
            return;
        }

        await notificationService.Send(new SendNotificationCommand(
            $"Mise à jour des données {module.Name}",
            $"Nouvelles données extraites ({string.Join(", ", report.ChangedSources)}).",
            NotificationType.Success,
            TargetModuleId: module.Id));
    }
}
