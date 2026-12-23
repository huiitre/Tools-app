namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Fleet carrier d'un commandant : dernier relevé connu de chaque sorte, et l'itinéraire qu'il suit.
public sealed record FleetCarrier(
    long Id,
    string CommanderFid,
    long CarrierId,
    string? Callsign,
    string? Name,
    CarrierFinance? Finance,
    CarrierFuel? Fuel,
    CarrierStatus? Status,
    CarrierPosition? Position,
    CarrierShips? Ships,
    CarrierJump? Jump,
    CarrierRoute? Route)
{
    private DateTime? LatestAt => new CarrierObservation(CarrierId, null, null, Finance, Fuel, Status, Position, Ships, Jump).LatestAt;

    public FleetCarrier Observe(CarrierObservation seen)
    {
        if (seen.CarrierId != CarrierId)
        {
            // Ancien carrier relu dans l'historique d'un autre poste : ignoré. Nouveau carrier : on repart de zéro.
            return seen.LatestAt > LatestAt || LatestAt is null
                ? new FleetCarrier(Id, CommanderFid, seen.CarrierId, null, null, null, null, null, null, null, null, null).Observe(seen)
                : this;
        }

        var fuel = Newest(Fuel, seen.Fuel);
        var status = seen.Status is not null && (Status is null || seen.Status.At >= Status.At) ? seen.Status : Status;
        var position = NewestPosition(seen.Position);

        return this with
        {
            Callsign = seen.Callsign ?? Callsign,
            Name = seen.Name ?? Name,
            Finance = seen.Finance is not null && (Finance is null || seen.Finance.At >= Finance.At) ? seen.Finance : Finance,
            Status = status,
            Ships = seen.Ships is not null && (Ships is null || seen.Ships.At >= Ships.At) ? seen.Ships : Ships,
            Jump = seen.Jump is not null && (Jump is null || seen.Jump.At >= Jump.At) ? seen.Jump : Jump,
            Position = position,
            Fuel = FuelAfterJump(fuel, position, status),
            Route = RouteAfterJump(position),
        };
    }

    public FleetCarrier Follow(CarrierRoute route) => this with { Route = route };

    public FleetCarrier AbandonRoute() => this with { Route = null };

    // Strictement plus récent : un relevé déjà connu ne doit pas effacer l'estimation faite depuis.
    private static CarrierFuel? Newest(CarrierFuel? known, CarrierFuel? seen) =>
        seen is not null && (known is null || seen.At > known.At) ? seen : known;

    // Même arrivée renvoyée avec des coordonnées trouvées depuis : elles complètent la position.
    private CarrierPosition? NewestPosition(CarrierPosition? seen)
    {
        if (seen is null || Position is null) return seen ?? Position;
        if (seen.SystemAddress == Position.SystemAddress) return Position.HasCoordinates ? Position : Position with { X = seen.X, Y = seen.Y, Z = seen.Z };
        return seen.At > Position.At ? seen : Position;
    }

    // Le jeu ne redonne le réservoir qu'à l'ouverture de la gestion du carrier : entre-temps, le saut est décompté.
    private CarrierFuel? FuelAfterJump(CarrierFuel? fuel, CarrierPosition? arrival, CarrierStatus? status)
    {
        if (fuel is null || arrival is null || Position is null || arrival.SystemAddress == Position.SystemAddress) return fuel;
        if (fuel.At >= arrival.At || Position.DistanceTo(arrival) is not { } distance) return fuel;

        // Réservoir relevé après la position connue : des sauts ont pu le précéder, seul le dernier est décompté.
        var jumped = fuel.At > Position.At ? Math.Min(distance, TritiumConsumption.JumpRangeLy) : distance;
        var used = TritiumConsumption.For(jumped, status?.UsedSpace ?? 0, fuel.Tonnes);
        return fuel with { Tonnes = Math.Max(0, fuel.Tonnes - used), Estimated = true };
    }

    // Arrivé à la dernière étape : l'itinéraire a rempli son rôle.
    private CarrierRoute? RouteAfterJump(CarrierPosition? position)
    {
        if (Route is null || position is null) return Route;
        var advanced = Route.ArriveAt(position.SystemAddress);
        return advanced.IsComplete ? null : advanced;
    }
}
