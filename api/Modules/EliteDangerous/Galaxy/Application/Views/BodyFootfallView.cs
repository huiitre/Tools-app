namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

// WasFootfalled nul : aucune donnée exploitable sur l'astre. SeenAt : date de l'observation.
public sealed record BodyFootfallView(int BodyId, bool? WasFootfalled, DateTime? SeenAt);
