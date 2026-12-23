using Tools.Api.Modules.Core.Extractors.Application.Ports;
using Tools.Api.Modules.Core.Extractors.Domain;
using Tools.Api.Modules.EliteDangerous.Sync.Application.Services;

namespace Tools.Api.Modules.EliteDangerous.Sync.Infrastructure;

// Branche la synchro des données de référence derrière l'extracteur Elite.
public sealed class EliteExtractorSync(EliteReferenceSynchronizer synchronizer) : IExtractorSync
{
    public ExtractorCode Code => ExtractorCode.EliteDangerous;

    public async Task<string> Sync() => (await synchronizer.Run()).Summary();
}
