namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Distance : depuis le départ, en années-lumière. Astres : du plus proche au plus lointain de l'étoile.
public sealed record FoundSystem(long Id64, string Name, double Distance, List<FoundBody> Bodies);

public sealed record FoundBody(
    int BodyId,
    string Name,
    string Subtype,
    string? Atmosphere,
    string? Volcanism,
    double? Gravity,
    double? Temperature,
    double? Pressure,
    double DistanceToArrival,
    int BiologicalSignals,
    long ScanValue,
    long MappingValue,
    DateTime? UpdatedAt);

// Total : astres correspondant aux critères, même ceux qui ne sont pas rendus (BodyCount les compte).
public sealed record BodySearchResult(int Total, int BodyCount, List<FoundSystem> Systems);

public sealed record GalaxyPosition(double X, double Y, double Z)
{
    public double DistanceTo(GalaxyPosition other) =>
        Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2) + Math.Pow(Z - other.Z, 2));
}
