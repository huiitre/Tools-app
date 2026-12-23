using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Application.Ports;

// Une source de données de référence Elite : FDevIDs, EDEngineer, données fixes…
public interface IEliteDataSource
{
    // Code noté dans le manifeste, par exemple fdevids.
    string Code { get; }

    // Version lue sans tout télécharger : un commit, une empreinte, une date fixe.
    Task<string> ReadVersion();

    Task<EliteSourceData> Read();
}
