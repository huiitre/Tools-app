using Tools.Api.Modules.Bourse.Imports.Domain;

namespace Tools.Api.Modules.Bourse.Imports.Application.Ports;

// Lecteur du relevé d'opérations d'un courtier. Un format inconnu ou une ligne illisible lève une
// erreur de validation : rien n'est importé à moitié.
public interface IBrokerStatementReader
{
    // Code du courtier, tel qu'il est stocké sur le compte (ex. FORTUNEO).
    string Broker { get; }
    string DisplayName { get; }

    IReadOnlyList<StatementLine> Read(byte[] content);
}
