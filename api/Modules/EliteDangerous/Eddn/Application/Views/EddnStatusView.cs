namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;

// Available : écoute permise par la configuration du serveur. Compteurs depuis le démarrage de l'API.
public sealed record EddnStatusView(
    bool Available,
    bool Listening,
    DateTime? ListeningSince,
    DateTime? LastMessageAt,
    int MessagesLastMinute,
    long Received,
    long Ignored,
    IReadOnlyDictionary<string, long> ReceivedByType);
