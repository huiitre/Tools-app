using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Itineraries.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Route à calculer entre les systèmes choisis dans une recherche. Range : portée de saut, en années-lumière.
public sealed record BodyRoute(string Source, string? Destination, double Range, List<RouteSystem> Systems)
{
    public const int MaxSystems = 500;
    public const double MaxRange = 500;

    // Système de départ et d'arrivée compris dans les choix : ils n'ont pas à être ordonnés.
    public List<string> StopsBetween =>
        [.. Systems.Select(system => system.Name).Where(name => !IsSame(name, Source) && !IsSame(name, Destination)).Distinct()];

    // Les atmosphères fines sont les seules à porter de la vie à prélever.
    public string Type => Systems.SelectMany(system => system.Bodies).Any(body => body.Atmosphere?.Contains("thin", StringComparison.OrdinalIgnoreCase) == true)
        ? ItineraryType.Exobiology
        : ItineraryType.Exploration;

    // Il reste au moins un système à rejoindre depuis le départ.
    public bool LeadsSomewhere => StopsBetween.Count > 0 || (!string.IsNullOrWhiteSpace(Destination) && !IsSame(Source, Destination));

    // Même route depuis le système choisi le plus proche, pour un départ que la source ne connaît pas encore.
    public BodyRoute FromNearestSystem() => this with { Source = Systems.MinBy(system => system.Distance)?.Name ?? Source };

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Source)) throw Invalid("Le système de départ est obligatoire.");
        if (Range is not (> 0 and <= MaxRange)) throw Invalid($"La portée de saut doit être comprise entre 0 et {MaxRange:0} al.");
        if (Systems.Count > MaxSystems) throw Invalid($"{MaxSystems} systèmes au plus par itinéraire.");
        if (Systems.DistinctBy(system => system.Id64).Count() != Systems.Count) throw Invalid("Un système est présent deux fois.");
        if (!LeadsSomewhere) throw Invalid("Choisis au moins un système autre que celui du départ.");
    }

    public static bool IsSame(string? name, string? other) => string.Equals(name?.Trim(), other?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static AppException Invalid(string message) => AppException.Validation("SEARCH_ROUTE_INVALID", message);
}

// Distance : depuis le départ de la recherche, en années-lumière.
public sealed record RouteSystem(long Id64, string Name, double Distance, List<RouteBody> Bodies);

public sealed record RouteBody(int BodyId, string Name, string Subtype, string? Atmosphere, double DistanceToArrival, long ScanValue, long MappingValue);
