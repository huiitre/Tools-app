using Tools.Api.Modules.Core.Extractors.Domain;

namespace Tools.Api.Modules.Core.Extractors.Application.Ports;

// Synchro en base des fichiers d'un extracteur, lancée après chaque mise à jour ; rend un résumé pour le rapport.
public interface IExtractorSync
{
    ExtractorCode Code { get; }

    Task<string> Sync();
}
