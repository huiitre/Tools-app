namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Relevés du carrier lus dans le journal du jeu. Chacun porte sa date (At) : le plus récent gagne, d'où qu'il vienne.

public sealed record CarrierFinance(long Balance, long AvailableBalance, DateTime At);

// Réservoir de tritium. Estimated : diminué par Tools à un saut, faute de relevé du jeu depuis.
public sealed record CarrierFuel(int Tonnes, bool Estimated, DateTime At);

// Service du carrier, sous son nom du journal (CrewRole). Enabled faux = suspendu.
public sealed record CarrierService(string Role, bool Installed, bool Enabled);

// HoldTritium : part de Cargo en tritium, suivie par Tools d'après les transferts ; null si elle n'a jamais été suivie.
public sealed record CarrierStatus(
    List<CarrierService> Services,
    int TotalCapacity,
    int FreeSpace,
    int Cargo,
    int ReservedSpace,
    string? DockingAccess,
    bool PendingDecommission,
    DateTime At,
    int? HoldTritium = null)
{
    // Services, marchandises et place réservée : tout ce qui alourdit le carrier.
    public int UsedSpace => TotalCapacity - FreeSpace;
}

// Coordonnées absentes si aucune source ne connaît le système.
public sealed record CarrierPosition(long SystemAddress, string SystemName, double? X, double? Y, double? Z, DateTime At)
{
    public bool HasCoordinates => X is not null && Y is not null && Z is not null;

    public double? DistanceTo(CarrierPosition other) =>
        HasCoordinates && other.HasCoordinates
            ? Math.Sqrt(Math.Pow(X!.Value - other.X!.Value, 2) + Math.Pow(Y!.Value - other.Y!.Value, 2) + Math.Pow(Z!.Value - other.Z!.Value, 2))
            : null;
}

public sealed record CarrierShip(int ShipId, string Type, string? Name, long? Value);

public sealed record CarrierShips(List<CarrierShip> Ships, DateTime At);

// Dernier saut demandé. ArrivedAt : arrivée vécue à bord, absente si le commandant était ailleurs.
// At = moment de la demande, de l'annulation ou de l'arrivée à bord.
public sealed record CarrierJump(
    long SystemAddress,
    string SystemName,
    string? BodyName,
    DateTime DepartsAt,
    bool Cancelled,
    DateTime? ArrivedAt,
    DateTime At);

// Ce que Tools vient de lire : un relevé absent ne change rien.
public sealed record CarrierObservation(
    long CarrierId,
    string? Callsign,
    string? Name,
    CarrierFinance? Finance,
    CarrierFuel? Fuel,
    CarrierStatus? Status,
    CarrierPosition? Position,
    CarrierShips? Ships,
    CarrierJump? Jump)
{
    public DateTime? LatestAt => new[] { Finance?.At, Fuel?.At, Status?.At, Position?.At, Ships?.At, Jump?.At }.Max();
}
