using Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Application.Views;

public sealed record FleetCarrierView(
    long Id,
    string CommanderFid,
    long CarrierId,
    string? Callsign,
    string? Name,
    CarrierFinance? Finance,
    CarrierFuel? Fuel,
    CarrierStatus? Status,
    CarrierRangeView? Range,
    List<ServiceUpkeep> Services,
    BalanceProjection? Balance,
    CarrierPosition? Position,
    CarrierShips? Ships,
    CarrierJump? Jump,
    CarrierRouteView? Route)
{
    public static FleetCarrierView From(FleetCarrier carrier, int thresholdMonths, DateTime now) => new(
        carrier.Id,
        carrier.CommanderFid,
        carrier.CarrierId,
        carrier.Callsign,
        carrier.Name,
        carrier.Finance,
        carrier.Fuel,
        carrier.Status,
        CarrierRangeView.From(carrier.Fuel, carrier.Status),
        carrier.Status is null ? [] : CarrierUpkeep.PerService(carrier.Status.Services),
        carrier.Finance is null || carrier.Status is null
            ? null
            : BalanceProjection.Create(carrier.Finance, CarrierUpkeep.Weekly(carrier.Status.Services), thresholdMonths, now),
        carrier.Position,
        carrier.Ships,
        carrier.Jump,
        carrier.Route is null ? null : CarrierRouteView.From(carrier.Route, carrier.Fuel, carrier.Status));
}

// WithHold : en ajoutant le tritium de la soute ; absent s'il n'y en a pas ou s'il n'est pas connu.
public sealed record CarrierRangeView(CarrierRange Tank, CarrierRange? WithHold)
{
    // Le chargement pèse sur chaque saut : sans relevé de la soute, pas de distance.
    public static CarrierRangeView? From(CarrierFuel? fuel, CarrierStatus? status) => fuel is null || status is null
        ? null
        : new CarrierRangeView(
            CarrierRange.Of(fuel.Tonnes, status.UsedSpace),
            status.HoldTritium is > 0 and var tritium ? CarrierRange.Of(fuel.Tonnes, status.UsedSpace, tritium) : null);
}

public sealed record CarrierRouteView(int CurrentIndex, List<CarrierRouteStepView> Steps)
{
    public static CarrierRouteView From(CarrierRoute route, CarrierFuel? fuel, CarrierStatus? status)
    {
        var tritium = fuel is null ? [] : TritiumProjection.Along(route, fuel.Tonnes, status?.UsedSpace ?? 0, status?.HoldTritium ?? 0);
        var firstRemaining = route.CurrentIndex + 1;
        return new CarrierRouteView(
            route.CurrentIndex,
            route.Steps.Select((step, index) => new CarrierRouteStepView(
                step,
                index < firstRemaining ? null : tritium.ElementAtOrDefault(index - firstRemaining))).ToList());
    }
}

// Tritium absent pour une étape déjà atteinte, ou tant que le réservoir n'a jamais été relevé.
public sealed record CarrierRouteStepView(CarrierRouteStep Step, TritiumAtStep? Tritium);

public sealed record FleetCarrierSettingsView(bool BalanceAlertEnabled, int BalanceThresholdMonths);
