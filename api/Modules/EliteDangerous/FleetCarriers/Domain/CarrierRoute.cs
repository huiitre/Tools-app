namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

public sealed record CarrierRouteStep(
    long SystemAddress,
    string SystemName,
    double X,
    double Y,
    double Z,
    // Depuis l'étape précédente.
    double DistanceLy,
    // Plein à faire dans ce système, d'après Spansh.
    bool MustRestock,
    int RestockTonnes,
    bool HasIcyRing,
    bool IsPristine,
    // Destination demandée au calcul (départ, étape ou arrivée), et non un simple relais.
    bool IsStop = false);

// Itinéraire suivi par le carrier. CurrentIndex = étape où il se trouve, -1 s'il n'est pas encore sur la route.
public sealed record CarrierRoute(List<CarrierRouteStep> Steps, int CurrentIndex)
{
    public const int NotStarted = -1;

    public bool IsComplete => CurrentIndex >= Steps.Count - 1;

    public static CarrierRoute Start(List<CarrierRouteStep> steps, long? carrierSystem) =>
        new(steps, carrierSystem is { } system ? steps.FindIndex(step => step.SystemAddress == system) : NotStarted);

    // La position du carrier fait foi, même après plusieurs sauts Tools fermé. Une route peut repasser par un même
    // système : c'est sa prochaine apparition qui compte.
    public CarrierRoute ArriveAt(long systemAddress)
    {
        if (CurrentIndex >= 0 && Steps[CurrentIndex].SystemAddress == systemAddress) return this;
        var reached = Steps.FindIndex(CurrentIndex + 1, step => step.SystemAddress == systemAddress);
        return reached < 0 ? this : this with { CurrentIndex = reached };
    }
}
