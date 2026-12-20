namespace Tools.Api.Modules.EliteDangerous.Galaxy.Application.Views;

// Astres d'un système déjà connus d'une source externe, aux unités et libellés du journal du jeu.
public sealed record KnownSystemView(long Id64, string Name, string Source, List<KnownBodyView> Bodies);

// Kind : « star » ou « planet ». Type : StarType ou PlanetClass du journal. Gravity en m/s², Pressure en Pa.
// UpdatedAt : dernière donnée reçue par la source sur l'astre.
public sealed record KnownBodyView(
    int BodyId,
    string Name,
    string Kind,
    string Type,
    double? DistanceLs,
    bool Landable,
    bool Terraformable,
    List<KnownParentView> Parents,
    string? Luminosity,
    string? Atmosphere,
    List<KnownShareView> AtmosphereComposition,
    double? Gravity,
    double? TemperatureK,
    double? Pressure,
    string? Volcanism,
    List<KnownShareView> Materials,
    double? OrbitalPeriodS,
    double? MassEm,
    double? StellarMass,
    int BiologicalSignals,
    int GeologicalSignals,
    List<string> Genera,
    DateTime? UpdatedAt);

// Kind : « star », « planet », « barycentre » ou « ring ».
public sealed record KnownParentView(string Kind, int Id);

public sealed record KnownShareView(string Name, double Percent);
