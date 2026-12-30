namespace Tools.Api.Modules.EliteDangerous.Eddn.Application.Views;

// Débit de l'écoute, affiché dans les pages Elite. History : messages par minute relevés à intervalle fixe, du plus ancien au plus récent.
public sealed record EddnActivityView(
    bool Available,
    bool Listening,
    DateTime? LastMessageAt,
    int MessagesPerMinute,
    IReadOnlyList<int> History);
