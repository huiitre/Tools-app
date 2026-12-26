using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

namespace Tools.Api.Modules.EliteDangerous.Searches.Domain;

// Trajet à calculer d'un système à un autre, saut par saut, avec le vaisseau du commandant. Cargo : tonnes à bord.
public sealed record TravelPlan(
    string Source, string Destination, bool UseNeutrons, bool RefuelEverywhere, int Cargo, MassStatistics Mass, JumpDrive Drive)
{
    public static TravelPlan For(TravelRequest request, ShipStatistics ship)
    {
        if (string.IsNullOrWhiteSpace(request.Source)) throw Invalid("Le système de départ est obligatoire.");
        if (string.IsNullOrWhiteSpace(request.Destination)) throw Invalid("Le système d'arrivée est obligatoire.");
        if (BodyRoute.IsSame(request.Source, request.Destination)) throw Invalid("Le départ et l'arrivée sont le même système.");
        if (request.Cargo < 0) throw Invalid("La cargaison ne peut pas être négative.");
        if (ship.Jump.Drive is not { } drive) throw Invalid("Ce vaisseau n'a pas de moteur FSD connu.");

        return new TravelPlan(
            request.Source.Trim(), request.Destination.Trim(), request.UseNeutrons, request.RefuelEverywhere, request.Cargo, ship.Mass, drive);
    }

    private static AppException Invalid(string message) => AppException.Validation("SEARCH_TRAVEL_INVALID", message);
}

public sealed record TravelRequest(string Source, string Destination, bool UseNeutrons, bool RefuelEverywhere, int Cargo);

// Trajet calculé. Neutrons, Refuels : arrêts où surcharger et où faire le plein. RouteData : route au format commun des itinéraires.
public sealed record PlannedTravel(string Source, string Destination, int Jumps, int Neutrons, int Refuels, double DistanceLy, string RouteData);
