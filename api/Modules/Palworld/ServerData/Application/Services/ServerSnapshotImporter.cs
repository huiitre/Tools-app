using System.Diagnostics;
using Tools.Api.Modules.Core.Common.Application.Ports;
using Tools.Api.Modules.Palworld.Common.Application.Ports;
using Tools.Api.Modules.Palworld.ServerData.Application.Data;
using Tools.Api.Modules.Palworld.ServerData.Application.Ports;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Services;

// Importe les snapshots en attente, un fichier par transaction, du plus ancien au plus récent.
//
// **Pas un SecuredUseCase** : la tâche de fond l'appelle sans utilisateur identifié. La route
// manuelle passe par ImportServerSnapshotsUseCase, qui contrôle le rôle avant de l'appeler.
//
// Un fichier en échec reste en place et sera retenté au passage suivant ; un fichier déjà importé
// mais encore présent est seulement déplacé.
public sealed class ServerSnapshotImporter(
    IServerSnapshotSource snapshotSource,
    IServerDataRepository serverDataRepository,
    IPalLookupRepository palLookupRepository,
    ITransactionManager transactionManager,
    ILogger<ServerSnapshotImporter> logger)
{
    // La tâche de fond et la route manuelle peuvent tomber sur les mêmes fichiers au même moment.
    private static readonly SemaphoreSlim SingleRun = new(1, 1);

    public async Task<ServerDataSyncReport> Run()
    {
        await SingleRun.WaitAsync();
        try
        {
            return await ImportPendingFiles();
        }
        finally
        {
            SingleRun.Release();
        }
    }

    private async Task<ServerDataSyncReport> ImportPendingFiles()
    {
        var pendingFiles = snapshotSource.ListPendingFiles();
        logger.LogInformation("Import des snapshots Palworld : {Count} fichier(s) en attente", pendingFiles.Count);

        var imported = 0;
        var alreadyImportedButNotMoved = 0;
        var failed = 0;

        foreach (var pending in pendingFiles)
        {
            var stopwatch = Stopwatch.StartNew();

            if (await serverDataRepository.IsFileAlreadyImported(pending.FileName))
            {
                logger.LogWarning("Snapshot {FileName} déjà importé mais encore présent : déplacé sans retraitement", pending.FileName);
                snapshotSource.Archive(pending);
                alreadyImportedButNotMoved++;
                continue;
            }

            try
            {
                var data = await snapshotSource.ReadAndParse(pending);
                logger.LogInformation(
                    "Snapshot Palworld lu : {FileName} (guildes={Guilds}, bases={Bases}, pals={Pals})",
                    pending.FileName, data.Guilds.Count, data.Bases.Count, data.PalInstances.Count);

                var palIdByTribeUpper = await palLookupRepository.FindIdByTribeUpper();

                await using (var transaction = await transactionManager.BeginAsync())
                {
                    await serverDataRepository.ImportSnapshot(pending.FileName, data, palIdByTribeUpper);
                    await transaction.CommitAsync();
                }

                snapshotSource.Archive(pending);
                imported++;
                logger.LogInformation(
                    "Snapshot Palworld importé et archivé : {FileName} ({ElapsedMs} ms)",
                    pending.FileName, stopwatch.ElapsedMilliseconds);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Échec de l'import du snapshot {FileName}, laissé en place pour le prochain passage", pending.FileName);
                failed++;
            }
        }

        logger.LogInformation(
            "Import des snapshots Palworld terminé : importés={Imported}, déplacés seulement={MovedOnly}, échecs={Failed}",
            imported, alreadyImportedButNotMoved, failed);

        return new ServerDataSyncReport(imported, alreadyImportedButNotMoved, failed);
    }
}
