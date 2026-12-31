using Tools.Api.Modules.EliteDangerous.SpanshImports.Domain;

namespace Tools.Api.Modules.EliteDangerous.SpanshImports.Application.Ports;

public interface IPopulatedGalaxySource
{
    // Le téléchargement avance au rythme de la lecture des systèmes : rien n'est gardé sur le disque.
    Task<IPopulatedGalaxy> Open(CancellationToken cancellationToken);
}

public interface IPopulatedGalaxy : IAsyncDisposable
{
    // Part déjà lue, de 0 à 1.
    double Progress { get; }

    IAsyncEnumerable<PopulatedSystem> ReadSystems(CancellationToken cancellationToken);
}
