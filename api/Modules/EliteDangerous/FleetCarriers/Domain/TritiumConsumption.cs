namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Tritium consommé par un saut : 5 t, plus la distance / 8 alourdie par le chargement.
// Formule vérifiée le 23/12/2026 sur les sauts réels du journal (499 al, 5 592 t : 81 t consommées).
public static class TritiumConsumption
{
    public const int TankCapacity = 1000;
    public const double JumpRangeLy = 500;
    public const int MaxCapacity = 25000;

    // Au-delà de la portée, plusieurs sauts : chacun paie ses 5 t.
    public static int For(double distanceLy, int usedSpace, int tankTonnes)
    {
        if (distanceLy <= 0) return 0;
        var jumps = Math.Ceiling(distanceLy / JumpRangeLy);
        return (int)Math.Round(jumps * 5 + distanceLy / 8 * Weight(usedSpace, tankTonnes));
    }

    // Longueur du saut que tout le réservoir permet, limitée à la portée ; 0 s'il ne couvre pas les 5 t de départ.
    public static double DistanceFor(int tankTonnes, int usedSpace) =>
        Math.Clamp((tankTonnes - 5) * 8 / Weight(usedSpace, tankTonnes), 0, JumpRangeLy);

    private static double Weight(int usedSpace, int tankTonnes) => 1 + (usedSpace + tankTonnes) / (double)MaxCapacity;
}
