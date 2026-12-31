namespace Tools.Api.Modules.EliteDangerous.Conflicts.Domain;

// Conflits entre factions d'un système, relevés par un joueur qui y est passé. ObservedAt : heure du jeu, en UTC.
public sealed record SystemConflicts(long SystemAddress, DateTime ObservedAt, IReadOnlyList<FactionConflict> Conflicts);

// Type : war, civilwar ou election ; Status : pending, active, ou vide une fois terminé, tels que le jeu les écrit.
// Stakes : stations ou bases que le perdant cède.
public sealed record FactionConflict(string Type, string Status, IReadOnlyList<string> Factions, IReadOnlyList<string> Stakes);
