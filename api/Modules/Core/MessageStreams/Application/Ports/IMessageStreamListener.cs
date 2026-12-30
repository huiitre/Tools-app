namespace Tools.Api.Modules.Core.MessageStreams.Application.Ports;

// Écoute d'un flux de messages en continu. Transport seulement : le contenu des messages appartient au module qui écoute.
public interface IMessageStreamListener
{
    // Donne les messages bruts un par un et se reconnecte seul ; ne se termine qu'à l'annulation.
    Task Listen(MessageStreamSource source, Func<byte[], Task> onMessage, CancellationToken cancellationToken);
}
