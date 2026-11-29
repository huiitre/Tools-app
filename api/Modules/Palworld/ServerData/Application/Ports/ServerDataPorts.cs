using Tools.Api.Modules.Palworld.ServerData.Application.Data;
using Tools.Api.Modules.Palworld.ServerData.Application.Views;

namespace Tools.Api.Modules.Palworld.ServerData.Application.Ports;

// Le dossier où l'extracteur serveur dépose ses snapshots.
public interface IServerSnapshotSource
{
    // Les snapshots en attente, du plus ancien au plus récent.
    List<PendingSnapshotFile> ListPendingFiles();

    Task<ServerSnapshotData> ReadAndParse(PendingSnapshotFile file);

    // Met le fichier de côté une fois importé. Sans effet s'il a déjà été déplacé.
    void Archive(PendingSnapshotFile file);
}

public interface IServerDataRepository
{
    Task<bool> IsFileAlreadyImported(string fileName);

    // À appeler dans la transaction du snapshot : tout le fichier, ou rien.
    Task ImportSnapshot(string fileName, ServerSnapshotData data, IReadOnlyDictionary<string, long> palIdByTribeUpper);
}

public interface IGuildQueryRepository
{
    Task<List<GuildSummaryView>> FindAllWithMembersAndBases();
}

public interface IPalInstanceQueryRepository
{
    Task<List<PalInstanceSummaryView>> FindByBaseId(Guid baseId);

    Task<List<PalInstanceSnapshotView>> FindHistoryByInstanceId(Guid instanceId);
}

public interface IServerInventoryQueryRepository
{
    Task<DateTime?> FindLastSyncedAt();

    Task<List<ServerPalInventoryView>> FindPresentPals();
}
