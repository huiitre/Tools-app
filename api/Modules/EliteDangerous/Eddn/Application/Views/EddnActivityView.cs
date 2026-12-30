namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;

// Débit de l'écoute, affiché dans les pages Elite.
public sealed record EddnActivityView(
    bool Available,
    bool Listening,
    DateTime? LastMessageAt,
    int MessagesPerMinute);
