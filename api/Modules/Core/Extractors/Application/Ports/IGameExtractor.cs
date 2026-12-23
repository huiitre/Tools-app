using Tools.Api.Modules.Core.Extractors.Application.Data;
using Tools.Api.Modules.Core.Extractors.Domain;
using Tools.Api.Modules.Core.Security.Domain;

namespace Tools.Api.Modules.Core.Extractors.Application.Ports;

// Un extracteur de jeu : il annonce la version de ses sources sans les télécharger, puis produit ses fichiers.
public interface IGameExtractor
{
    ExtractorCode Code { get; }

    // Module dont les membres sont notifiés d'une mise à jour.
    ModuleCode Module { get; }

    // Dossier sous la racine des assets, par exemple tools_elite_dangerous.
    string AssetsFolder { get; }

    Task<IReadOnlyList<SourceVersion>> ReadSourceVersions();

    // changedSources permet de ne retélécharger que ce qui a bougé ; un extracteur peut tout relire.
    Task<Extraction> Extract(IReadOnlyList<string> changedSources);
}
