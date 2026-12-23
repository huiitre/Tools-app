namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Tritium consommé par un saut : 5 t, plus la distance / 8 alourdie par le chargement.
// Formule vérifiée le 23/12/2026 sur les sauts réels du journal (499 al, 5 592 t : 81 t consommées).
public static class TritiumConsumption
{
    public const int TankCapacity = 1000;
    public const double JumpRangeLy = 500;
    private const double MaxCapacity = 25000;

    // Au-delà de la portée, plusieurs sauts : chacun paie ses 5 t.
    public static int For(double distanceLy, int usedSpace, int tankTonnes)
    {
        if (distanceLy <= 0) return 0;
        var jumps = Math.Ceiling(distanceLy / JumpRangeLy);
        return (int)Math.Round(jumps * 5 + distanceLy / 8 * (1 + (usedSpace + tankTonnes) / MaxCapacity));
    }
}
