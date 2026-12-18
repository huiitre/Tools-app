using Tools.Api.Modules.Bourse.Common.Application;
using Tools.Api.Modules.Bourse.Imports.Application.Ports;

namespace Tools.Api.Modules.Bourse.Imports.Application.Services;

// Lecteurs de relevés enregistrés, un par courtier.
public sealed class BrokerStatementReaders(IEnumerable<IBrokerStatementReader> readers)
{
    private readonly Dictionary<string, IBrokerStatementReader> byBroker =
        readers.ToDictionary(r => r.Broker, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<IBrokerStatementReader> All => byBroker.Values;

    public bool Supports(string broker) => byBroker.ContainsKey(broker);

    public IBrokerStatementReader For(string broker) =>
        byBroker.GetValueOrDefault(broker) ?? throw BourseErrors.BrokerUnsupported(broker);
}
