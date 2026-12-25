using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Route à calculer : du départ à la dernière destination, en passant par les autres dans l'ordre donné.
public sealed record CarrierRoutePlan(string Source, List<string> Destinations, int Tank, int UsedSpace, int HoldTritium)
{
    // Chaque étape allonge le calcul, qui doit tenir dans une requête.
    public const int MaxDestinations = 10;

    // Sans relevé du réservoir et du chargement, le tritium de la route serait faux.
    public static CarrierRoutePlan For(FleetCarrier carrier, string? source, List<string> destinations)
    {
        var names = destinations.Select(name => name.Trim()).Where(name => name.Length > 0).ToList();
        if (names.Count is 0 or > MaxDestinations)
            throw AppException.Validation("FLEET_CARRIER_PLAN_INVALID", $"Indique de 1 à {MaxDestinations} destinations.");
        if (carrier.Fuel is null || carrier.Status is null)
            throw AppException.Validation("FLEET_CARRIER_NEVER_READ", "Réservoir et chargement inconnus : ouvre d'abord la gestion du carrier en jeu.");
        var from = string.IsNullOrWhiteSpace(source) ? carrier.Position?.SystemName : source.Trim();
        if (from is null)
            throw AppException.Validation("FLEET_CARRIER_PLAN_INVALID", "Indique le système de départ.");

        return new CarrierRoutePlan(from, names, carrier.Fuel.Tonnes, carrier.Status.UsedSpace, carrier.Status.HoldTritium ?? 0);
    }
}

// Route calculée, pas encore suivie. TritiumUsed : total des sauts.
public sealed record PlannedCarrierRoute(List<CarrierRouteStep> Steps, int TritiumUsed)
{
    public int Jumps => Steps.Count - 1;
    public double DistanceLy => Steps.Sum(step => step.DistanceLy);
    // Ce que ni le réservoir ni la soute ne couvrent.
    public int TritiumToBuy => Steps.Sum(step => step.RestockTonnes);
}
