namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Système trouvé. Distance : depuis le départ, en années-lumière. FactionState : état de la faction qui le contrôle.
public sealed record MatchingSystem(
    long Id64,
    string Name,
    double Distance,
    string? Allegiance,
    string? FactionState,
    string? ControllingFaction,
    string? Government,
    string? Economy,
    string? Security,
    long Population,
    bool NeedsPermit,
    DateTime? UpdatedAt);

// Total : systèmes correspondant aux critères, même ceux qui ne sont pas rendus.
public sealed record SystemSearchResult(int Total, List<MatchingSystem> Systems);
